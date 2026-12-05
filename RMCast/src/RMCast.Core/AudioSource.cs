using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text;
using ManagedBass;
using RMCast.Transport;

namespace RMCast.Core;

internal abstract class AudioSource : IDisposable
{
    public abstract int SampleRate { get; }
    public virtual string? Title => null;
    public abstract int Read(byte[] buffer, CancellationToken token);
    public abstract void Dispose();
}

internal sealed class AirSource : AudioSource
{
    private readonly NamedPipeClientStream _pipe;
    private readonly byte[] _header = new byte[sizeof(int)];
    private readonly CancellationTokenSource _readDeadline;
    public override int SampleRate { get; }
    private string? _title;
    public override string? Title => _title;

    public AirSource(string pipeName, CancellationToken token)
    {
        _pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.In,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        _readDeadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        try
        {
            _pipe.ConnectAsync(1800, token).GetAwaiter().GetResult();
            SampleRate = ReadHeader(token);
            if (!AirPipeProtocol.IsValidSampleRate(SampleRate))
                throw new IOException("Invalid Air sample rate.");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public override int Read(byte[] buffer, CancellationToken token)
    {
        int length = ReadHeader(token);
        if (length > 0 && length <= AirPipeProtocol.MaxAudioBytes && length % AirPipeProtocol.BytesPerFrame == 0)
        {
            ReadExactly(buffer, length, token);
            return length;
        }
        if (length is < 0 and >= -AirPipeProtocol.MaxTitleBytes)
        {
            ReadExactly(buffer, -length, token);
            _title = Encoding.UTF8.GetString(buffer, 0, -length).Trim();
            return 0;
        }
        throw new IOException("Invalid Air payload.");
    }

    private int ReadHeader(CancellationToken token)
    {
        ReadExactly(_header, _header.Length, token);
        return BinaryPrimitives.ReadInt32LittleEndian(_header);
    }

    private void ReadExactly(byte[] buffer, int length, CancellationToken token)
    {
        _readDeadline.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            _pipe.ReadExactlyAsync(buffer.AsMemory(0, length), _readDeadline.Token).AsTask().GetAwaiter().GetResult();
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new TimeoutException("Air input timed out.");
        }
        finally
        {
            _readDeadline.CancelAfter(Timeout.InfiniteTimeSpan);
        }
    }

    public override void Dispose()
    {
        _pipe.Dispose();
        _readDeadline.Dispose();
    }
}

internal sealed class RecordingSource : AudioSource
{
    private readonly int _recording;
    public override int SampleRate => 44100;

    public RecordingSource(int device)
    {
        if (!Bass.RecordInit(device))
            throw new CastFailure("InputUnavailable", Bass.LastError);

        _recording = Bass.RecordStart(SampleRate, 2, BassFlags.Float, null!, IntPtr.Zero);
        if (_recording == 0)
        {
            var error = Bass.LastError;
            Bass.RecordFree();
            throw new CastFailure("InputUnavailable", error);
        }
    }

    public override int Read(byte[] buffer, CancellationToken token)
    {
        int available = Bass.ChannelGetData(_recording, IntPtr.Zero, 0);
        if (available < 0)
            throw new CastFailure("InputUnavailable", Bass.LastError);

        int length = Math.Min(available, 8192);
        length -= length % AirPipeProtocol.BytesPerFrame;
        if (length == 0)
        {
            token.WaitHandle.WaitOne(15);
            return 0;
        }
        int read = Bass.ChannelGetData(_recording, buffer, length);
        if (read < 0)
            throw new CastFailure("InputUnavailable", Bass.LastError);
        return read;
    }

    public override void Dispose() => Bass.RecordFree();
}
