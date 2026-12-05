namespace RMCast.Transport;

// The first signed little-endian int is the sample rate. Each following int
// gives the payload size: positive for stereo float PCM, negative for a UTF-8 title.
public static class AirPipeProtocol
{
    public const int BytesPerFrame = 2 * sizeof(float);
    public const int MaxAudioBytes = 256 * 1024;
    public const int MaxTitleBytes = 1024;
    public static bool IsValidSampleRate(int rate) => rate is >= 8000 and <= 384000;
}
