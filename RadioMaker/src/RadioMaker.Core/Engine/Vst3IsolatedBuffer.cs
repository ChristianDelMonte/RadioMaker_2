using System.IO.MemoryMappedFiles;

namespace RadioMaker.Core.Engine;

/// <summary>Single-writer, single-reader stereo ring shared by the preview and its worker.</summary>
internal sealed unsafe class Vst3IsolatedBuffer : IDisposable
{
    internal const int Capacity = 524288;
    internal const int Channels = 2;
    private const int HeaderSize = 64;
    internal const long FileSize = HeaderSize + (long)Capacity * Channels * sizeof(float);

    internal const int Starting = 0, Running = 1, Completed = 2, Failed = 3, Unavailable = 4;
    private readonly MemoryMappedFile _mapping;
    private readonly MemoryMappedViewAccessor _view;
    private readonly byte* _data;

    internal Vst3IsolatedBuffer(FileStream file)
    {
        if (file.Length != FileSize) throw new InvalidDataException("Invalid VST3 preview buffer size.");

        _mapping = MemoryMappedFile.CreateFromFile(file, null, FileSize, MemoryMappedFileAccess.ReadWrite,
            HandleInheritability.None, leaveOpen: true);
        try
        {
            _view = _mapping.CreateViewAccessor(0, FileSize);
            byte* pointer = null;
            _view.SafeMemoryMappedViewHandle.AcquirePointer(ref pointer);
            _data = pointer + _view.PointerOffset;
        }
        catch
        {
            _mapping.Dispose();
            throw;
        }
    }

    internal long Produced => Volatile.Read(ref ((long*)_data)[0]);
    internal long Consumed => Volatile.Read(ref ((long*)_data)[1]);
    internal int State
    {
        get => (int)Volatile.Read(ref ((long*)_data)[2]);
        set => Volatile.Write(ref ((long*)_data)[2], (long)value);
    }
    internal bool StopRequested => Volatile.Read(ref ((long*)_data)[3]) != 0;
    internal void RequestStop() => Volatile.Write(ref ((long*)_data)[3], 1L);

    internal void Write(ReadOnlySpan<float> samples, long firstFrame)
    {
        var slot = (int)(firstFrame % Capacity);
        var count = Math.Min(samples.Length, (Capacity - slot) * Channels);
        var ring = (float*)(_data + HeaderSize);
        samples[..count].CopyTo(new Span<float>(ring + slot * Channels, count));
        samples[count..].CopyTo(new Span<float>(ring, samples.Length - count));
        Volatile.Write(ref ((long*)_data)[0], firstFrame + samples.Length / Channels);
    }

    internal int ReplaceAvailable(float* samples, int frames, long firstFrame, bool bypass)
    {
        var acquired = false;
        try
        {
            _view.SafeMemoryMappedViewHandle.DangerousAddRef(ref acquired);
            var readyFrames = bypass || State is Failed or Unavailable
                ? 0 : (int)Math.Clamp(Produced - firstFrame, 0, frames);
            if (readyFrames > 0)
            {
                var slot = (int)(firstFrame % Capacity);
                var count = Math.Min(readyFrames, Capacity - slot) * Channels;
                var ring = (float*)(_data + HeaderSize);
                new ReadOnlySpan<float>(ring + slot * Channels, count).CopyTo(new Span<float>(samples, count));
                var remainder = readyFrames * Channels - count;
                new ReadOnlySpan<float>(ring, remainder).CopyTo(new Span<float>(samples + count, remainder));
            }
            Volatile.Write(ref ((long*)_data)[1], firstFrame + frames);
            return readyFrames;
        }
        catch (ObjectDisposedException) { return 0; }
        finally
        {
            if (acquired) _view.SafeMemoryMappedViewHandle.DangerousRelease();
        }
    }

    public void Dispose()
    {
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
        _mapping.Dispose();
    }
}
