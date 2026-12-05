using System.Reflection;
using System.Runtime.InteropServices;
using ManagedBass;
using ManagedBass.Enc;

namespace RMCast.Core;

internal static class NativeAudio
{
    private static readonly Lazy<bool> Available = new(Load);
    public static bool IsAvailable => Available.Value;

    private static bool Load()
    {
        string platform = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        string architecture = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
        string runtime = Path.Combine(AppContext.BaseDirectory, "runtimes", $"{platform}-{architecture}", "native");
        string FileName(string name) => OperatingSystem.IsWindows() ? $"{name}.dll" :
            OperatingSystem.IsMacOS() ? $"lib{name}.dylib" : $"lib{name}.so";

        var libraries = new Dictionary<string, nint>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in new[] { "bass", "bassenc", "bassenc_mp3" })
        {
            if (!NativeLibrary.TryLoad(Path.Combine(runtime, FileName(name)), out var handle))
            {
                foreach (nint loaded in libraries.Values.Distinct().Reverse()) NativeLibrary.Free(loaded);
                return false;
            }
            libraries.Add(name, handle);
            libraries.TryAdd(FileName(name), handle);
        }

        nint Resolve(string name, Assembly assembly, DllImportSearchPath? path) =>
            libraries.GetValueOrDefault(name);

        NativeLibrary.SetDllImportResolver(typeof(Bass).Assembly, Resolve);
        NativeLibrary.SetDllImportResolver(typeof(BassEnc).Assembly, Resolve);
        NativeLibrary.SetDllImportResolver(typeof(NativeAudio).Assembly, Resolve);
        return true;
    }

    [DllImport("bassenc_mp3", EntryPoint = "BASS_Encode_MP3_Start", ExactSpelling = true)]
    internal static extern int StartMp3(int channel, [MarshalAs(UnmanagedType.LPUTF8Str)] string options,
        EncodeFlags flags, nint callback, nint user);

    [DllImport("bassenc", EntryPoint = "BASS_Encode_CastInit", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool StartCast(int encoder,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string endpoint,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string password,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string content,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
        nint url, nint genre, nint description, nint headers, int bitrate, int flags);
}
