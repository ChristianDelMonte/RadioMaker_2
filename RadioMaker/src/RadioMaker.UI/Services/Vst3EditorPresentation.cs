using Avalonia.Controls;
using Avalonia.Threading;
using RadioMaker.Core.Engine;
using RadioMaker.UI.Views;

namespace RadioMaker.UI.Services;

internal sealed class Vst3EditorPresentation(Vst3PreviewEffect effect, bool live)
{
    private readonly TaskCompletionSource<Vst3EffectState?> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(OperatingSystem.IsLinux() ? 16 : 100)
    };
    private Window? _legacyOwner;
    private Vst3ParametersWindow? _parameters;
    private bool _nativeOpen;

    public Task<Vst3EffectState?> ShowAsync()
    {
        if (TryOpenNativeEditor())
        {
            _nativeOpen = true;
            _timer.Tick += OnNativeTick;
            _timer.Start();
        }
        else
        {
            var parameters = new Vst3ParametersWindow();
            parameters.LoadEffect(effect, live);
            parameters.Closed += (_, _) =>
            {
                _parameters = null;
                _completion.TrySetResult(parameters.SavedState);
            };
            _parameters = parameters;
            parameters.Show();
            parameters.Activate();
        }
        return _completion.Task;
    }

    private bool TryOpenNativeEditor()
    {
        try { return effect.TryOpenStandaloneEditor(); }
        catch (EntryPointNotFoundException)
        {
            // Previously built bridges take an owner handle. Keep that window
            // invisible and off the taskbar while the native editor is open.
            var owner = new Window
            {
                Width = 1, Height = 1, Opacity = 0, ShowInTaskbar = false,
                ShowActivated = false, WindowDecorations = WindowDecorations.None,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                TransparencyLevelHint = [WindowTransparencyLevel.Transparent]
            };
            _legacyOwner = owner;
            try
            {
                if (Vst3PreviewEffect.NativeEditorHandleDescriptor is not { } descriptor ||
                    owner.TryGetPlatformHandle() is not { } handle || handle.HandleDescriptor != descriptor)
                    throw new InvalidOperationException("The VST3 bridge does not support this window system.");

                if (OperatingSystem.IsMacOS()) owner.Show();
                if (effect.TryOpenEditor(handle.Handle)) return true;
            }
            catch
            {
                CloseLegacyOwner();
                throw;
            }
            CloseLegacyOwner();
            return false;
        }
    }

    private void OnNativeTick(object? sender, EventArgs args)
    {
        try
        {
            if (effect.PumpEditor()) return;
            CloseNative();
            _completion.TrySetResult(effect.CaptureState(flushEdits: !live));
        }
        catch (Exception ex)
        {
            CloseNative();
            _completion.TrySetException(ex);
        }
    }

    public void Close()
    {
        _completion.TrySetResult(null);
        CloseNative();
        _parameters?.Close();
        _parameters = null;
    }

    private void CloseNative()
    {
        _timer.Stop();
        _timer.Tick -= OnNativeTick;
        try
        {
            if (!_nativeOpen) return;
            _nativeOpen = false;
            effect.CloseEditor();
        }
        finally { CloseLegacyOwner(); }
    }

    private void CloseLegacyOwner()
    {
        _legacyOwner?.Close();
        _legacyOwner = null;
    }
}
