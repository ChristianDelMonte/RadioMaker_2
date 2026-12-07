using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace RadioMaker.Core.Engine;

public sealed record Vst3PreviewParameter(int Index, string Title, int StepCount, double Value);
public sealed record Vst3ParameterSetting(uint Id, double Value);
public sealed record Vst3EffectState(byte[]? Component, byte[]? Controller, Vst3ParameterSetting[] Parameters);

/// <summary>One VST3 effect instance hosted in an auxiliary process.</summary>
public sealed class Vst3PreviewEffect : IDisposable
{
    private readonly EffectHandle _effect;
    private int _failed;

    private Vst3PreviewEffect(string pluginPath, EffectHandle effect)
    {
        _effect = effect;
        DisplayName = Path.GetFileNameWithoutExtension(pluginPath);
    }

    public string DisplayName { get; }
    internal bool HasFailed => Volatile.Read(ref _failed) != 0;

    public unsafe IReadOnlyList<Vst3PreviewParameter> GetParameters()
    {
        if (_effect.IsClosed) return Array.Empty<Vst3PreviewParameter>();

        var parameters = new List<Vst3PreviewParameter>();
        var count = NativeParameterCount(_effect);
        char* title = stackalloc char[128];
        for (var index = 0; index < count; index++)
        {
            if (NativeGetParameter(_effect, index, title, out var steps, out var value) != 0)
                parameters.Add(new Vst3PreviewParameter(index, new string(title), steps, value));
        }

        return parameters;
    }

    public unsafe string? FormatParameter(int index, double value)
    {
        if (_effect.IsClosed) return null;

        char* formatted = stackalloc char[128];
        return NativeFormatParameter(_effect, index, value, formatted) != 0 ? new string(formatted) : null;
    }

    public bool TrySetParameter(int index, double value)
        => !_effect.IsClosed && NativeSetParameter(_effect, index, value) != 0;

    public static string? NativeEditorHandleDescriptor =>
        OperatingSystem.IsWindows() ? "HWND" :
        OperatingSystem.IsMacOS() ? "NSWindow" :
        OperatingSystem.IsLinux() ? "XID" : null;

    public bool TryOpenEditor(IntPtr owner)
        => NativeEditorHandleDescriptor is not null && !_effect.IsClosed &&
           owner != IntPtr.Zero && NativeOpenEditor(_effect, owner) != 0;

    /// <summary>Opens the plugin editor, or returns false when the plugin has no editor.</summary>
    public bool TryOpenStandaloneEditor()
    {
        ObjectDisposedException.ThrowIf(_effect.IsClosed, this);
        return NativeOpenStandaloneEditor(_effect) switch
        {
            1 => true,
            0 => false,
            _ => throw new InvalidOperationException("The plugin editor could not be opened on this system.")
        };
    }

    public bool PumpEditor()
        => !_effect.IsClosed && NativePumpEditor(_effect) != 0;

    public void CloseEditor()
    {
        if (NativeEditorHandleDescriptor is not null && !_effect.IsClosed)
            NativeCloseEditor(_effect);
    }

    public static Vst3PreviewEffect Open(string pluginPath, int sampleRate, Vst3EffectState? state = null)
    {
        pluginPath = Path.TrimEndingDirectorySeparator(pluginPath);
        if (!string.Equals(Path.GetExtension(pluginPath), ".vst3", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Expected a local .vst3 file or folder.", nameof(pluginPath));

        var error = new byte[1024];
        var effect = new EffectHandle(NativeOpen(pluginPath, sampleRate, error, error.Length));
        if (effect.IsInvalid)
        {
            effect.Dispose();
            var length = Array.IndexOf(error, (byte)0);
            throw new InvalidOperationException(
                Encoding.UTF8.GetString(error, 0, length < 0 ? error.Length : length));
        }

        var result = new Vst3PreviewEffect(pluginPath, effect);
        try
        {
            if (state is not null) result.RestoreState(state);
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    public unsafe Vst3EffectState CaptureState(bool flushEdits = true)
    {
        // The offline editor has no audio thread to deliver pending edits.
        if (flushEdits)
        {
            Span<float> silence = stackalloc float[512 * 2];
            silence.Clear();
            fixed (float* buffer = silence)
                Process((IntPtr)buffer, 512);
        }
        if (HasFailed) throw new InvalidOperationException("VST3 rejected the parameter changes.");

        var parameters = new List<Vst3ParameterSetting>();
        int count = NativeWritableParameterCount(_effect);
        for (int slot = 0; slot < count; slot++)
            if (NativeGetEditedParameter(_effect, slot, out uint id, out double value) != 0)
                parameters.Add(new Vst3ParameterSetting(id, value));
        return new Vst3EffectState(CaptureStatePart(0), CaptureStatePart(1), parameters.ToArray());
    }

    private byte[]? CaptureStatePart(int part)
    {
        int length = NativeGetState(_effect, part, null, 0);
        if (length == 0) return null;
        if (length is < 0 or > 4 * 1024 * 1024)
            throw new InvalidDataException("Could not capture VST3 state.");
        var bytes = new byte[length];
        if (NativeGetState(_effect, part, bytes, length) != length)
            throw new InvalidDataException("Could not copy VST3 state.");
        return bytes;
    }

    private void RestoreState(Vst3EffectState state)
    {
        if (state.Component is { Length: > 0 } component && NativeSetState(_effect, 0, component, component.Length) == 0 ||
            state.Controller is { Length: > 0 } controller && NativeSetState(_effect, 1, controller, controller.Length) == 0)
            throw new InvalidDataException("The plugin rejected the saved VST3 state.");
        foreach (var parameter in state.Parameters)
            NativeSetParameterById(_effect, parameter.Id, parameter.Value);
    }

    internal void Process(IntPtr buffer, int frames)
    {
        if (Volatile.Read(ref _failed) != 0)
            return;

        var acquired = false;
        try
        {
            _effect.DangerousAddRef(ref acquired);
            if (NativeProcess(_effect.DangerousGetHandle(), buffer, frames) == 0)
                Volatile.Write(ref _failed, 1);
        }
        catch (ObjectDisposedException) { }
        finally
        {
            if (acquired) _effect.DangerousRelease();
        }
    }

    public static unsafe bool CheckProcessing(string pluginPath, int sampleRate)
    {
        using var effect = Open(pluginPath, sampleRate);
        const int frames = 512;
        Span<float> samples = stackalloc float[frames * 2];
        for (var block = 0; block < 4; block++)
        {
            for (var i = 0; i < samples.Length; i++)
                samples[i] = block == 0 ? 0 : (float)(0.1 * Math.Sin(i * 0.17));

            fixed (float* buffer = samples)
                effect.Process((IntPtr)buffer, frames);

            if (Volatile.Read(ref effect._failed) != 0) return false;
            foreach (var sample in samples)
                if (!float.IsFinite(sample)) return false;
        }

        return true;
    }

    public void Dispose() => _effect.Dispose();

    private sealed class EffectHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public EffectHandle(IntPtr value) : base(ownsHandle: true) => SetHandle(value);
        protected override bool ReleaseHandle()
        {
            NativeClose(handle);
            return true;
        }
    }

    private const string BridgeName = "RadioMakerVst3";

    public static bool IsBridgeInstalled
    {
        get
        {
            var fileName = OperatingSystem.IsWindows() ? BridgeName + ".dll" :
                OperatingSystem.IsLinux() ? "lib" + BridgeName + ".so" :
                OperatingSystem.IsMacOS() ? "lib" + BridgeName + ".dylib" : null;

            return fileName is not null && File.Exists(Path.Combine(AppContext.BaseDirectory, fileName));
        }
    }

    [DllImport(BridgeName, EntryPoint = "rm_vst3_get_state", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeGetState(EffectHandle effect, int part, [Out] byte[]? bytes, int length);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_set_state", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeSetState(EffectHandle effect, int part, byte[] bytes, int length);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_writable_parameter_count", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeWritableParameterCount(EffectHandle effect);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_get_edited_parameter", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeGetEditedParameter(EffectHandle effect, int slot, out uint id, out double value);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_set_parameter_by_id", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeSetParameterById(EffectHandle effect, uint id, double value);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_open", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr NativeOpen([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        double rate, [Out] byte[] error, int errorSize);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_process", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeProcess(IntPtr effect, IntPtr samples, int frames);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_close", CallingConvention = CallingConvention.Cdecl)]
    private static extern void NativeClose(IntPtr effect);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_parameter_count", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeParameterCount(EffectHandle effect);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_get_parameter", CallingConvention = CallingConvention.Cdecl)]
    private static extern unsafe int NativeGetParameter(EffectHandle effect, int index, char* title,
        out int steps, out double value);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_format_parameter", CallingConvention = CallingConvention.Cdecl)]
    private static extern unsafe int NativeFormatParameter(EffectHandle effect, int index, double value, char* text);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_set_parameter", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeSetParameter(EffectHandle effect, int index, double value);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_open_editor", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeOpenEditor(EffectHandle effect, IntPtr owner);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_open_standalone_editor", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativeOpenStandaloneEditor(EffectHandle effect);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_close_editor", CallingConvention = CallingConvention.Cdecl)]
    private static extern void NativeCloseEditor(EffectHandle effect);

    [DllImport(BridgeName, EntryPoint = "rm_vst3_pump_editor", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NativePumpEditor(EffectHandle effect);
}
