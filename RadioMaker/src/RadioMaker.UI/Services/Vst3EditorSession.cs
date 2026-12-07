using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using RadioMaker.Core.Engine;
using RadioMaker.UI.Localization;

namespace RadioMaker.UI.Services;

internal static class Vst3EditorSession
{
    internal const string WorkerArgument = "--vst3-edit";
    private const int Cancelled = 2;
    private const int Failed = 3;
    private const int MaxStateFile = 12 * 1024 * 1024;

    internal static async Task<Vst3EffectState?> EditAsync(string plugin, int rate, Vst3EffectState? state,
        CancellationToken cancellationToken)
    {
        var scratch = Directory.CreateTempSubdirectory("radiomaker-vst3-edit-");
        var path = Path.Combine(scratch.FullName, "state.json");
        try
        {
            if (state is not null)
                await WriteStateAsync(path, state, cancellationToken);

            var start = Vst3PreviewProbe.CreateWorkerStartInfo();
            foreach (var argument in new[] { WorkerArgument, plugin, path, rate.ToString(CultureInfo.InvariantCulture),
                         LocalizationService.CurrentLanguage, Environment.ProcessId.ToString(CultureInfo.InvariantCulture) })
                start.ArgumentList.Add(argument);
            using var worker = Process.Start(start) ?? throw new InvalidOperationException("Cannot start VST3 editor.");
            try { await worker.WaitForExitAsync(cancellationToken); }
            catch (OperationCanceledException)
            {
                try { if (!worker.HasExited) worker.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
                try { await worker.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(2)); }
                catch (TimeoutException) { }
                throw;
            }

            if (worker.ExitCode == Cancelled) return null;
            if (worker.ExitCode != 0 || !File.Exists(path))
                throw new InvalidOperationException($"VST3 editor exited with code {worker.ExitCode}.");
            return ReadState(path);
        }
        finally
        {
            try { scratch.Delete(recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    internal static async Task WriteStateAsync<T>(string path, T state, CancellationToken token)
    {
        await using var file = File.Create(path);
        await JsonSerializer.SerializeAsync(file, state, cancellationToken: token);
    }

    internal static int RunWorker(string[] args)
    {
        if (args.Length != 6 || !int.TryParse(args[3], NumberStyles.None, CultureInfo.InvariantCulture, out int rate) ||
            rate is < 8000 or > 384000 ||
            !int.TryParse(args[5], NumberStyles.None, CultureInfo.InvariantCulture, out int parentId) || parentId <= 0)
            return Failed;
        try
        {
            Vst3PreviewProbe.SuppressCrashDialog();
            using var parent = Process.GetProcessById(parentId);
            Vst3EditorApplication.Configure(args[1], args[2], rate, args[4], parent);
            return AppBuilder.Configure<Vst3EditorApplication>()
                .UsePlatformDetect().WithInterFont()
                .StartWithClassicDesktopLifetime([]);
        }
        catch (Exception) { return Failed; }
    }

    private static Vst3EffectState ReadState(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > MaxStateFile) throw new InvalidDataException("VST3 state is too large.");
        return JsonSerializer.Deserialize<Vst3EffectState>(file) ?? throw new InvalidDataException("Missing VST3 state.");
    }

    internal sealed class Vst3EditorApplication : Application
    {
        private static (string Plugin, string File, int Rate, string Language, Process Parent) _request;

        internal static void Configure(string plugin, string file, int rate, string language, Process parent)
            => _request = (plugin, file, rate, language, parent);

        public override void Initialize() => Styles.Add(new FluentTheme());

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
                throw new InvalidOperationException("VST3 editing requires a desktop.");
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            LocalizationService.Apply(_request.Language, persist: false);

            var state = File.Exists(_request.File) ? ReadState(_request.File) : null;
            var effect = Vst3PreviewEffect.Open(_request.Plugin, _request.Rate, state);
            Dispatcher.UIThread.Post(() => _ = CompleteEditAsync(desktop, effect));
            base.OnFrameworkInitializationCompleted();
        }

        private static async Task CompleteEditAsync(IClassicDesktopStyleApplicationLifetime desktop,
            Vst3PreviewEffect effect)
        {
            using var ownedEffect = effect;
            var presentation = new Vst3EditorPresentation(effect, live: false);
            var monitor = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            monitor.Tick += (_, _) => { if (_request.Parent.HasExited) presentation.Close(); };
            monitor.Start();
            int exitCode = Failed;
            try
            {
                var state = await presentation.ShowAsync();
                if (state is null) exitCode = Cancelled;
                else
                {
                    using (var file = File.Create(_request.File))
                        JsonSerializer.Serialize(file, state);
                    exitCode = 0;
                }
            }
            catch (Exception) { }
            finally
            {
                monitor.Stop();
                presentation.Close();
            }
            desktop.Shutdown(exitCode);
        }
    }
}
