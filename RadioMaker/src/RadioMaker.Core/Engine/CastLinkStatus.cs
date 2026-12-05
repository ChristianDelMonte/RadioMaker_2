namespace RMCast.Transport;

public enum CastLinkState : byte { Disconnected, Connecting, Streaming, Retrying, Error, Stopping }
public enum CastLinkProtocol : byte { None, Icecast, Shoutcast }

public readonly record struct CastLinkStatus(CastLinkState State, CastLinkProtocol Protocol)
{
    public const int FrameSize = 2;

    public static string PipeName(string airPipe) => airPipe + "-status";

    public byte[] Encode() => [(byte)State, (byte)Protocol];

    public static bool TryDecode(ReadOnlySpan<byte> frame, out CastLinkStatus status)
    {
        status = default;
        if (frame.Length != FrameSize || frame[0] > (byte)CastLinkState.Stopping ||
            frame[1] > (byte)CastLinkProtocol.Shoutcast) return false;
        status = new((CastLinkState)frame[0], (CastLinkProtocol)frame[1]);
        return true;
    }
}
