using System.Diagnostics;
using ManagedBass;
using RadioMaker.Core.Abstractions;

namespace RadioMaker.Core.Engine;

/// <summary>Runs the VST3 chain on a device's final mix without calling plugins from the audio thread.</summary>
public sealed class Vst3AirProcessor : IDisposable
{
    public const int MaximumEffects = 8;
    private const int BlockFrames = 512;
    private const int Channels = Vst3IsolatedBuffer.Channels;
    private const int BytesPerFrame = Channels * sizeof(float);
    private static readonly StreamProcedure KeepDeviceRunning = WriteSilence;
    private readonly int _mix;
    private readonly int _dsp;
    private readonly int _keepAlive;
    private readonly DSPProcedure _callback;
    private readonly ExchangeFile _input;
    private readonly ExchangeFile _output;
    private readonly Process _worker;
    private readonly float[] _dryDelay;
    private long _frames;
    private int _delayIndex;
    private int _updateCount;
    private int _disposed;
    private int _fallback;
    private int _workerFailed;
    private int _bypass;

    private Vst3AirProcessor(int mix, int rate, int keepAlive, ExchangeFile input, ExchangeFile output, Process worker)
    {
        _mix = mix;
        _keepAlive = keepAlive;
        _input = input;
        _output = output;
        _worker = worker;
        _dryDelay = new float[(rate / 10) * Channels];
        _callback = ProcessMix;
        _dsp = Bass.ChannelSetDSP(mix, _callback, IntPtr.Zero, 0);
        if (_dsp == 0) throw new InvalidOperationException($"BASS device DSP: {Bass.LastError}");
        if (!Bass.ChannelPlay(keepAlive))
        {
            var error = Bass.LastError;
            Bass.ChannelRemoveDSP(mix, _dsp);
            throw new InvalidOperationException($"BASS keep-alive stream: {error}");
        }
    }

    private static unsafe int WriteSilence(int handle, IntPtr samples, int length, IntPtr user)
    {
        new Span<byte>((void*)samples, length).Clear();
        return length;
    }

    public bool IsAttached => Bass.ChannelGetInfo(_mix, out _);
    public bool IsFallingBack => Volatile.Read(ref _fallback) != 0;
    public bool WorkerFailed => Volatile.Read(ref _workerFailed) != 0;
    public int WorkerProcessId => _worker.Id;
    public bool Bypass
    {
        get => Volatile.Read(ref _bypass) != 0;
        set => Volatile.Write(ref _bypass, value ? 1 : 0);
    }

    public void CheckWorker()
    {
        if (_worker.HasExited)
            Volatile.Write(ref _workerFailed, 1);
    }

    public static int GetDeviceSampleRate(IAudioBus? bus)
    {
        var mix = (bus as BassBus)?.GetDeviceMix() ?? 0;
        return mix != 0 && Bass.ChannelGetInfo(mix, out var info) ? info.Frequency : 0;
    }

    public static async Task<Vst3AirProcessor> AttachAsync(IAudioBus bus,
        Func<string, string, int, Process> startWorker, CancellationToken cancellationToken)
    {
        var mix = (bus as BassBus)?.GetDeviceMix() ?? 0;
        if (mix == 0 || !Bass.ChannelGetInfo(mix, out var info) || info.Channels != Channels ||
            info.Frequency is < 8000 or > 384000)
            throw new NotSupportedException("VST3 requires a stereo BASS device mix.");

        ExchangeFile? input = null;
        ExchangeFile? output = null;
        Process? worker = null;
        int keepAlive = 0;
        try
        {
            input = new ExchangeFile();
            output = new ExchangeFile();
            worker = startWorker(input.Path, output.Path, info.Frequency);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                while (output.Buffer.State == Vst3IsolatedBuffer.Starting && !worker.HasExited)
                    await Task.Delay(20, deadline.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("VST3 air worker startup timed out.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (output.Buffer.State != Vst3IsolatedBuffer.Running || worker.HasExited)
                throw new InvalidOperationException("VST3 air worker could not start.");
            if (bus is not BassBus currentBus || currentBus.GetDeviceMix() != mix)
                throw new InvalidOperationException("BASS device mix changed during VST3 startup.");

            // BASS otherwise stops asking for output between tracks, which would
            // cut off buffered dry audio and any tail produced by the effects.
            keepAlive = currentBus.CreateDeviceKeepAlive(info.Frequency, KeepDeviceRunning);
            if (keepAlive == 0 || Bass.ChannelGetDevice(keepAlive) != Bass.ChannelGetDevice(mix))
                throw new InvalidOperationException("Could not keep the BASS device mix running.");
            return new Vst3AirProcessor(mix, info.Frequency, keepAlive, input, output, worker);
        }
        catch
        {
            if (keepAlive != 0) Bass.StreamFree(keepAlive);
            input?.Buffer.RequestStop();
            input?.Dispose();
            output?.Dispose();
            ScheduleCleanup(worker,
                new[] { input?.Path, output?.Path }.OfType<string>().ToArray());
            throw;
        }
    }

    private unsafe void ProcessMix(int dsp, int channel, IntPtr samples, int length, IntPtr user)
    {
        if (samples == IntPtr.Zero || length <= 0 || length % BytesPerFrame != 0) return;

        Interlocked.Increment(ref _updateCount);
        try
        {
            if (Volatile.Read(ref _disposed) != 0) return;
            var frames = length / BytesPerFrame;
            var mixed = (float*)samples;
            var next = _frames + frames;
            var input = _input.Buffer;
            var output = _output.Buffer;
            if (output.State != Vst3IsolatedBuffer.Running || next - input.Consumed > Vst3IsolatedBuffer.Capacity)
                Volatile.Write(ref _workerFailed, 1);
            if (!WorkerFailed)
                input.Write(new ReadOnlySpan<float>(mixed, frames * Channels), _frames);

            long delay = _dryDelay.Length / Channels;
            int lead = (int)Math.Clamp(delay - _frames, 0L, frames);
            // Keep the audio flowing while filling the delay line. After that the
            // original is always aligned with processed audio, including on failure.
            for (int i = 0; i < frames * Channels; i++)
            {
                float dry = _dryDelay[_delayIndex];
                _dryDelay[_delayIndex] = mixed[i];
                if (i >= lead * Channels)
                    mixed[i] = dry;
                if (++_delayIndex == _dryDelay.Length) _delayIndex = 0;
            }

            int ready = frames - lead;
            if (ready > 0)
            {
                long first = _frames + lead - delay;
                bool bypass = Bypass;
                bool wetReady = !WorkerFailed && !bypass && output.Produced >= first + ready;
                int replaced = output.ReplaceAvailable(mixed + lead * Channels, ready, first, bypass: !wetReady);
                Volatile.Write(ref _fallback, !bypass && replaced != ready ? 1 : 0);
            }
            _frames = next;
        }
        finally { Interlocked.Decrement(ref _updateCount); }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        try
        {
            Bass.ChannelRemoveDSP(_mix, _dsp);
            Bass.StreamFree(_keepAlive);
        }
        finally
        {
            _input.Buffer.RequestStop();
            _ = Task.Run(async () =>
            {
                while (Volatile.Read(ref _updateCount) != 0)
                    await Task.Delay(10).ConfigureAwait(false);
                _input.Dispose();
                _output.Dispose();
                ScheduleCleanup(_worker, _input.Path, _output.Path);
            });
        }
    }

    public static int RunWorker(string inputPath, string outputPath, int rate, int parentId,
        IReadOnlyList<string> pluginPaths, IReadOnlyList<Vst3EffectState?>? states = null,
        Func<IReadOnlyList<Vst3PreviewEffect>, Func<int>, Action, int>? runWithEditor = null)
    {
        using var parent = Process.GetProcessById(parentId);
        using var inputFile = new FileStream(inputPath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
        using var outputFile = new FileStream(outputPath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
        using var input = new Vst3IsolatedBuffer(inputFile);
        using var output = new Vst3IsolatedBuffer(outputFile);
        var effects = new List<Vst3PreviewEffect>(pluginPaths.Count);
        try
        {
            if (pluginPaths.Count is < 1 or > MaximumEffects || (states is not null && states.Count != pluginPaths.Count))
                throw new ArgumentException("Invalid VST3 air chain size.", nameof(pluginPaths));
            for (int index = 0; index < pluginPaths.Count; index++)
                effects.Add(Vst3PreviewEffect.Open(pluginPaths[index], rate, states?[index]));

            output.State = Vst3IsolatedBuffer.Running;
            int ProcessAudio() => ProcessWorkerAudio(parent, input, output, effects);
            return runWithEditor is null ? ProcessAudio() : runWithEditor(effects, ProcessAudio, input.RequestStop);
        }
        catch
        {
            output.State = Vst3IsolatedBuffer.Failed;
            return 1;
        }
        finally
        {
            for (int i = effects.Count - 1; i >= 0; i--)
                effects[i].Dispose();
        }
    }

    private static unsafe int ProcessWorkerAudio(Process parent, Vst3IsolatedBuffer input,
        Vst3IsolatedBuffer output, IReadOnlyList<Vst3PreviewEffect> effects)
    {
        var nextParentCheck = Environment.TickCount64 + 500;
        var block = stackalloc float[BlockFrames * Channels];
        var samples = new ReadOnlySpan<float>(block, BlockFrames * Channels);
        long frame = 0;
        while (!input.StopRequested)
        {
            if (Environment.TickCount64 >= nextParentCheck)
            {
                if (parent.HasExited) break;
                nextParentCheck = Environment.TickCount64 + 500;
            }
            if (input.Produced < frame + BlockFrames ||
                frame + BlockFrames - output.Consumed > Vst3IsolatedBuffer.Capacity)
            {
                Thread.Sleep(1);
                continue;
            }
            if (input.ReplaceAvailable(block, BlockFrames, frame, bypass: false) != BlockFrames)
                throw new InvalidDataException("Missing VST3 air input frames.");

            foreach (var effect in effects)
            {
                effect.Process((IntPtr)block, BlockFrames);
                if (effect.HasFailed) throw new InvalidOperationException($"VST3 processing failed: {effect.DisplayName}");
                foreach (float sample in samples)
                    if (!float.IsFinite(sample))
                        throw new InvalidDataException($"Invalid VST3 output: {effect.DisplayName}");
            }
            output.Write(samples, frame);
            frame += BlockFrames;
        }
        return 0;
    }

    private static void ScheduleCleanup(Process? worker, params string[] paths)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                if (worker is not null)
                {
                    using var gracePeriod = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    try { await worker.WaitForExitAsync(gracePeriod.Token); }
                    catch (OperationCanceledException)
                    {
                        if (!worker.HasExited) worker.Kill(entireProcessTree: true);
                        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                        await worker.WaitForExitAsync(deadline.Token);
                    }
                }
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            catch (OperationCanceledException) { }
            finally
            {
                worker?.Dispose();
                foreach (var path in paths)
                {
                    try { File.Delete(path); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        });
    }

    private sealed class ExchangeFile : IDisposable
    {
        private readonly FileStream _file;
        public string Path { get; }
        public Vst3IsolatedBuffer Buffer { get; }

        public ExchangeFile()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"radiomaker-vst3-air-{Guid.NewGuid():N}.buffer");
            var options = new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.ReadWrite,
                Share = FileShare.ReadWrite | FileShare.Delete, Options = FileOptions.DeleteOnClose
            };
            if (!OperatingSystem.IsWindows())
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            _file = new FileStream(Path, options);
            try
            {
                _file.SetLength(Vst3IsolatedBuffer.FileSize);
                Buffer = new Vst3IsolatedBuffer(_file);
            }
            catch
            {
                _file.Dispose();
                ScheduleCleanup(null, Path);
                throw;
            }
        }

        public void Dispose()
        {
            Buffer.Dispose();
            _file.Dispose();
        }
    }
}
