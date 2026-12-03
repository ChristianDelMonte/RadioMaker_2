using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using RadioMaker.Core.Engine;
using RadioMaker.UI.Localization;

namespace RadioMaker.UI.Services;

/// <summary>Checks a VST3 module in a disposable RadioMaker process before previewing it.</summary>
internal static class Vst3PreviewProbe
{
    internal const string WorkerArgument = "--vst3-preview-probe";
    internal const string AirWorkerArgument = "--vst3-air-worker";
    private const string SuccessPrefix = "RadioMakerVst3Probe:";
    private const int Rejected = 64;
    private const int BridgeUnavailable = 65;

    internal static async Task CheckAsync(string pluginPath, int sampleRate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var start = CreateWorkerStartInfo();
        start.RedirectStandardOutput = true;
        var token = Guid.NewGuid().ToString("N");
        start.ArgumentList.Add(WorkerArgument);
        start.ArgumentList.Add(pluginPath);
        start.ArgumentList.Add(sampleRate.ToString(CultureInfo.InvariantCulture));
        start.ArgumentList.Add(token);

        using var worker = StartWorker(start);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        var output = ReadOutputTailAsync(worker.StandardOutput, deadline.Token);
        try
        {
            await worker.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            var response = await output.WaitAsync(deadline.Token).ConfigureAwait(false);
            if (worker.ExitCode == 0 && response.Contains(SuccessPrefix + token, StringComparison.Ordinal))
                return;

            throw Error(worker.ExitCode switch
            {
                Rejected => "ProbeRejected",
                BridgeUnavailable => "BridgeUnavailable",
                _ => "ProbeCrashed"
            });
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw Error("ProbeTimedOut");
        }
        finally
        {
            deadline.Cancel();
            if (!worker.HasExited)
            {
                try { worker.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            }
            try { await output.WaitAsync(TimeSpan.FromMilliseconds(250)).ConfigureAwait(false); }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (TimeoutException) { }
        }
    }

    internal static ProcessStartInfo CreateWorkerStartInfo()
    {
        var executable = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executable))
            throw Error("ProbeStartFailed");

        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(Program).Assembly.Location);
        return start;
    }

    internal static Process StartAirWorker(string inputPath, string outputPath, int sampleRate,
        IReadOnlyList<string> plugins, string? statePath, string editorPipe)
    {
        var start = CreateWorkerStartInfo();
        foreach (var argument in new[] { AirWorkerArgument, inputPath, outputPath,
                     sampleRate.ToString(CultureInfo.InvariantCulture), Environment.ProcessId.ToString(CultureInfo.InvariantCulture) })
            start.ArgumentList.Add(argument);
        if (statePath is not null)
        {
            start.ArgumentList.Add("--state");
            start.ArgumentList.Add(statePath);
        }
        start.ArgumentList.Add("--editor");
        start.ArgumentList.Add(editorPipe);
        start.ArgumentList.Add(LocalizationService.CurrentLanguage);
        foreach (var plugin in plugins)
            start.ArgumentList.Add(plugin);
        return StartWorker(start);
    }

    internal static int RunAirWorker(string[] args)
    {
        if (args.Length < 6 ||
            !int.TryParse(args[3], NumberStyles.None, CultureInfo.InvariantCulture, out int rate) ||
            rate is < 8000 or > 384000 ||
            !int.TryParse(args[4], NumberStyles.None, CultureInfo.InvariantCulture, out int parentId) || parentId <= 0)
            return Rejected;

        bool hasState = args[5] == "--state";
        int firstPlugin = hasState ? 7 : 5;
        if (firstPlugin >= args.Length) return Rejected;
        string? editorPipe = null;
        string language = "es";
        if (args[firstPlugin] == "--editor")
        {
            if (args.Length - firstPlugin < 4 ||
                !Guid.TryParseExact(args[firstPlugin + 1], "N", out _)) return Rejected;
            editorPipe = args[firstPlugin + 1];
            language = args[firstPlugin + 2];
            firstPlugin += 3;
        }
        if (args.Length - firstPlugin is < 1 or > Vst3AirProcessor.MaximumEffects) return Rejected;

        var uninitializeOle = InitializeWorker();
        try
        {
            Vst3EffectState?[]? states = null;
            if (hasState)
            {
                using var input = File.OpenRead(args[6]);
                if (input.Length > 128 * 1024 * 1024) return Rejected;
                states = JsonSerializer.Deserialize<Vst3EffectState?[]>(input);
                if (states is null) return Rejected;
            }
            if (editorPipe is not null) Vst3LiveEditor.InitializeGui(language);
            return Vst3AirProcessor.RunWorker(args[1], args[2], rate, parentId, args[firstPlugin..], states,
                editorPipe is null ? null : (effects, process, stop) => new Vst3LiveEditor(editorPipe, effects).Run(process, stop));
        }
        catch (Exception) { return Rejected; }
        finally { if (uninitializeOle) OleUninitialize(); }
    }

    private static Process StartWorker(ProcessStartInfo start)
    {
        try { return Process.Start(start) ?? throw Error("ProbeStartFailed"); }
        catch (System.ComponentModel.Win32Exception ex) { throw Error("ProbeStartFailed", ex); }
    }

    private static async Task<string> ReadOutputTailAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        const int maxTail = 4096;
        var buffer = new char[1024];
        var tail = new StringBuilder();
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false)) > 0)
        {
            tail.Append(buffer, 0, read);
            if (tail.Length > maxTail) tail.Remove(0, tail.Length - maxTail);
        }
        return tail.ToString();
    }

    internal static int RunWorker(string[] args)
    {
        if (args.Length != 4 || !Guid.TryParseExact(args[3], "N", out _) ||
            !int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out var rate) ||
            rate <= 0 || rate > 768000)
            return Rejected;

        var uninitializeOle = InitializeWorker();

        try
        {
            if (!Vst3PreviewEffect.CheckProcessing(args[1], rate))
                return Rejected;

            Console.WriteLine(SuccessPrefix + args[3]);
            Console.Out.Flush();
            return 0;
        }
        catch (DllNotFoundException) { return BridgeUnavailable; }
        catch (BadImageFormatException) { return BridgeUnavailable; }
        catch (EntryPointNotFoundException) { return BridgeUnavailable; }
        catch (ArgumentException) { return Rejected; }
        catch (InvalidOperationException) { return Rejected; }
        finally
        {
            if (uninitializeOle) OleUninitialize();
        }
    }

    private static bool InitializeWorker()
    {
        if (!OperatingSystem.IsWindows()) return false;
        SuppressCrashDialog();
        return OleInitialize(IntPtr.Zero) >= 0;
    }

    internal static void SuppressCrashDialog()
    {
        if (OperatingSystem.IsWindows())
            SetErrorMode(0x0001 | 0x0002);
    }

    private static InvalidOperationException Error(string key, Exception? inner = null)
        => new(LocalizationService.GetString("Loc.Vst3Air." + key), inner);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint SetErrorMode(uint mode);

    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern int OleInitialize(IntPtr reserved);

    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern void OleUninitialize();
}
