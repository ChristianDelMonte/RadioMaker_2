using System.Buffers.Binary;

namespace RMCast.Transport;

public enum CastLinkState : byte { Disconnected, Connecting, Streaming, Retrying, Error, Stopping }
public enum CastLinkProtocol : byte { None, Icecast, Shoutcast }

public readonly record struct CastLinkStatus(CastLinkState State, CastLinkProtocol Protocol,
    int? Listeners = null, int? Peak = null, int? Capacity = null, int Seconds = 0)
{
    public const int FrameSize = 18;

    public static string PipeName(string airPipe) => airPipe + "-status-v2";

    public byte[] Encode()
    {
        var frame = new byte[FrameSize];
        frame[0] = (byte)State;
        frame[1] = (byte)Protocol;
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(2), Listeners ?? -1);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(6), Peak ?? -1);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(10), Capacity ?? -1);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(14), Seconds);
        return frame;
    }

    public static bool TryDecode(ReadOnlySpan<byte> frame, out CastLinkStatus status)
    {
        status = default;
        if (frame.Length != FrameSize || frame[0] > (byte)CastLinkState.Stopping ||
            frame[1] > (byte)CastLinkProtocol.Shoutcast) return false;
        static int? Count(ReadOnlySpan<byte> bytes) =>
            BinaryPrimitives.ReadInt32LittleEndian(bytes) is >= 0 and var n ? n : null;
        status = new((CastLinkState)frame[0], (CastLinkProtocol)frame[1],
            Count(frame[2..]), Count(frame[6..]), Count(frame[10..]), Count(frame[14..]) ?? 0);
        return true;
    }
}
