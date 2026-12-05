using System.Buffers;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using ManagedBass;
using RadioMaker.Core.Abstractions;
using RMCast.Transport;

namespace RadioMaker.Core.Engine;

/// <summary>Copies the final device mix for RMCast without performing pipe I/O on the audio thread.</summary>
public sealed class AirCastCapture : IDisposable
{
    private readonly Channel<(byte[] Buffer, int Length)> _blocks =
        Channel.CreateBounded<(byte[], int)>(new BoundedChannelOptions(12)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.Wait
        });

    private static readonly StreamProcedure Silence = WriteSilence;
    private readonly DSPProcedure _callback;
    private readonly int _mix;
    private readonly int _keepAlive;
    private readonly int _dsp;
    private readonly int _channels;
    public int SampleRate { get; }

    private AirCastCapture(int mix, int keepAlive, int sampleRate, int channels)
    {
        _mix = mix;
        _keepAlive = keepAlive;
        _channels = channels;
        SampleRate = sampleRate;
        _callback = Capture;
        _dsp = Bass.ChannelSetDSP(mix, _callback, IntPtr.Zero, -100);
        if (_dsp == 0 || !Bass.ChannelPlay(keepAlive))
        {
            _blocks.Writer.TryComplete();
            if (_dsp != 0) Bass.ChannelRemoveDSP(mix, _dsp);
            ReturnPendingBlocks();
            throw new IOException("Could not attach the RMCast capture.");
        }
    }

    public static AirCastCapture Attach(IAudioBus? bus)
    {
        var bassBus = bus as BassBus;
        int mix = bassBus?.GetDeviceMix() ?? 0;
        if (bassBus is null || mix == 0 || !Bass.ChannelGetInfo(mix, out var info) ||
            info.Channels is < 1 or > 8 || !AirPipeProtocol.IsValidSampleRate(info.Frequency))
            throw new IOException("The Air device format is unavailable.");

        int keepAlive = bassBus.CreateDeviceKeepAlive(info.Frequency, Silence);
        try
        {
            if (keepAlive == 0 || Bass.ChannelGetDevice(keepAlive) != Bass.ChannelGetDevice(mix))
                throw new IOException("Could not keep the Air device running.");
            return new AirCastCapture(mix, keepAlive, info.Frequency, info.Channels);
        }
        catch
        {
            if (keepAlive != 0) Bass.StreamFree(keepAlive);
            throw;
        }
    }

    public bool Matches(IAudioBus? bus) => bus is BassBus bassBus && bassBus.GetDeviceMix() == _mix;

    public async ValueTask<(byte[] Buffer, int Length)> ReadAsync(CancellationToken token)
    {
        var block = await _blocks.Reader.ReadAsync(token).ConfigureAwait(false);
        return _channels == 2 ? block : ConvertToStereo(block.Buffer, block.Length);
    }

    private (byte[] Buffer, int Length) ConvertToStereo(byte[] buffer, int length)
    {
        int frames = length / (_channels * sizeof(float));
        int stereoLength = frames * AirPipeProtocol.BytesPerFrame;
        var samples = MemoryMarshal.Cast<byte, float>(buffer.AsSpan(0, length));
        // Capture reserves room for stereo in a mono block. Surround can be
        // folded forward in place because the output frames are smaller.
        var stereo = MemoryMarshal.Cast<byte, float>(buffer.AsSpan(0, stereoLength));
        if (_channels == 1)
        {
            for (int frame = frames - 1; frame >= 0; frame--)
                stereo[frame * 2] = stereo[frame * 2 + 1] = samples[frame];
            return (buffer, stereoLength);
        }

        const float surround = 0.70710678f;
        for (int frame = 0; frame < frames; frame++)
        {
            var source = samples.Slice(frame * _channels, _channels);
            // BASS places front L/R first, then center and LFE when present.
            float center = _channels == 4 ? 0 : source[2] * surround;
            float left = source[0] + center;
            float right = source[1] + center;
            switch (_channels)
            {
                case 4:
                    left += source[2] * surround;
                    right += source[3] * surround;
                    break;
                case 5:
                    left += source[3] * surround;
                    right += source[4] * surround;
                    break;
                case 6:
                    left += source[4] * surround;
                    right += source[5] * surround;
                    break;
                case 7:
                    left += (source[4] + source[5]) * surround;
                    right += (source[4] + source[6]) * surround;
                    break;
                case 8:
                    left += (source[4] + source[6]) * surround;
                    right += (source[5] + source[7]) * surround;
                    break;
            }
            stereo[frame * 2] = Math.Clamp(left, -1f, 1f);
            stereo[frame * 2 + 1] = Math.Clamp(right, -1f, 1f);
        }
        return (buffer, stereoLength);
    }

    // The owner releases the native handles on the UI thread, then the pipe
    // reader drains any outstanding pooled blocks on its own thread.
    public void Dispose()
    {
        if (!_blocks.Writer.TryComplete()) return;
        Bass.ChannelRemoveDSP(_mix, _dsp);
        Bass.StreamFree(_keepAlive);
    }

    public void ReturnPendingBlocks()
    {
        while (_blocks.Reader.TryRead(out var block))
            ArrayPool<byte>.Shared.Return(block.Buffer);
    }

    private void Capture(int dsp, int channel, IntPtr samples, int length, IntPtr user)
    {
        if (samples == IntPtr.Zero || length is <= 0 or > AirPipeProtocol.MaxAudioBytes ||
            length % (_channels * sizeof(float)) != 0) return;

        int capacity = _channels == 1 ? length * 2 : length;
        if (capacity > AirPipeProtocol.MaxAudioBytes) return;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(capacity);
        Marshal.Copy(samples, buffer, 0, length);
        if (!_blocks.Writer.TryWrite((buffer, length)))
            ArrayPool<byte>.Shared.Return(buffer);
    }

    private static unsafe int WriteSilence(int handle, IntPtr samples, int length, IntPtr user)
    {
        new Span<byte>((void*)samples, length).Clear();
        return length;
    }
}
