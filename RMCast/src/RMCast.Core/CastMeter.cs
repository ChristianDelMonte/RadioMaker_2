using System.Runtime.InteropServices;

namespace RMCast.Core;

/// <summary>Accumulates the stereo PCM peaks between UI reads.</summary>
public sealed class CastMeter
{
    private long _peaks;

    internal void AddBlock(ReadOnlySpan<byte> pcm)
    {
        var samples = MemoryMarshal.Cast<byte, float>(pcm);
        float left = 0;
        float right = 0;
        for (int i = 0; i + 1 < samples.Length; i += 2)
        {
            float l = Math.Abs(samples[i]);
            float r = Math.Abs(samples[i + 1]);
            if (l > left) left = l;
            if (r > right) right = r;
        }
        if (left == 0 && right == 0) return;

        // Pack both channels into one atomic value so reading and clearing
        // the interval never loses a block or mixes channels from different reads.
        long observed;
        long combined;
        do
        {
            observed = Interlocked.Read(ref _peaks);
            var previous = Unpack(observed);
            combined = Pack(Math.Max(previous.Left, Math.Min(left, 1f)),
                Math.Max(previous.Right, Math.Min(right, 1f)));
        }
        while (Interlocked.CompareExchange(ref _peaks, combined, observed) != observed);
    }

    public (float Left, float Right) ReadPeaks() => Unpack(Interlocked.Exchange(ref _peaks, 0));

    internal void Clear() => Interlocked.Exchange(ref _peaks, 0);

    private static long Pack(float left, float right) =>
        ((long)BitConverter.SingleToInt32Bits(left) << 32) | (uint)BitConverter.SingleToInt32Bits(right);

    private static (float Left, float Right) Unpack(long packed) =>
        (BitConverter.Int32BitsToSingle((int)(packed >> 32)), BitConverter.Int32BitsToSingle((int)packed));
}
