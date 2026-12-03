using System.Buffers.Binary;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using RadioMaker.Core.Engine;
using RadioMaker.UI.Localization;
using RadioMaker.UI.Views;

namespace RadioMaker.UI.Services;

internal sealed class Vst3LiveEditor(string pipeName, IReadOnlyList<Vst3PreviewEffect> effects)
{
    private const int MaxResponseBytes = 12 * 1024 * 1024;
    private Vst3ParametersWindow? _window;

    internal static void InitializeGui(string language)
    {
        AppBuilder.Configure<EditorApplication>().UsePlatformDetect().WithInterFont().SetupWithoutStarting();
        LocalizationService.Apply(language, persist: false);
    }

    internal static async Task<Vst3EffectState?> OpenAsync(string pipeName, int processId, int index,
        CancellationToken cancellationToken)
    {
        using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        if (OperatingSystem.IsWindows())
            AllowSetForegroundWindow(processId);
        await pipe.ConnectAsync(2000, cancellationToken);
        await pipe.WriteAsync(new[] { checked((byte)index) }, cancellationToken);
        var header = new byte[sizeof(int)];
        await pipe.ReadExactlyAsync(header, cancellationToken);
        int length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length == 0) return null;
        if (length is < 0 or > MaxResponseBytes) throw new InvalidDataException("VST3 editor response is invalid.");
        var response = new byte[length];
        await pipe.ReadExactlyAsync(response, cancellationToken);
        return JsonSerializer.Deserialize<Vst3EffectState>(response);
    }

    internal int Run(Func<int> processAudio, Action stopAudio)
    {
        using var lifetime = new CancellationTokenSource();
        var server = Task.Run(() => ListenAsync(lifetime.Token));
        var audio = Task.Factory.StartNew(() =>
        {
            try { return processAudio(); }
            finally { lifetime.Cancel(); }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        try { Dispatcher.UIThread.MainLoop(lifetime.Token); }
        finally
        {
            stopAudio();
            lifetime.Cancel();
            _window?.Close();
            try { server.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { }
            finally { audio.GetAwaiter().GetResult(); }
        }
        return audio.Result;
    }

    private async Task ListenAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            using var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                var index = new byte[1];
                await pipe.ReadExactlyAsync(index, token).ConfigureAwait(false);
                if (index[0] >= effects.Count) throw new InvalidDataException("Unknown VST3 effect.");
                var edit = await Dispatcher.UIThread.InvokeAsync(() => ShowEffect(index[0]), DispatcherPriority.Normal, token);
                var state = await edit.WaitAsync(token).ConfigureAwait(false);
                var data = state is null ? [] : JsonSerializer.SerializeToUtf8Bytes(state);
                if (data.Length > MaxResponseBytes) throw new InvalidDataException("VST3 state is too large.");
                byte[] header = new byte[sizeof(int)];
                BinaryPrimitives.WriteInt32LittleEndian(header, data.Length);
                await pipe.WriteAsync(header, token).ConfigureAwait(false);
                await pipe.WriteAsync(data, token).ConfigureAwait(false);
            }
            catch (IOException) when (!token.IsCancellationRequested) { }
            catch (InvalidOperationException) when (!token.IsCancellationRequested) { }
        }
    }

    private Task<Vst3EffectState?> ShowEffect(int index)
    {
        var completion = new TaskCompletionSource<Vst3EffectState?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var window = new Vst3ParametersWindow();
        window.LoadEffect(effects[index], live: true);
        _window = window;
        window.Closed += (_, _) =>
        {
            _window = null;
            completion.TrySetResult(window.SavedState);
        };
        window.Show();
        window.Activate();
        return completion.Task;
    }

    private sealed class EditorApplication : Application
    {
        public override void Initialize() => Styles.Add(new FluentTheme());
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AllowSetForegroundWindow(int processId);
}
