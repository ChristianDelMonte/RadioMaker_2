using System;
using System.Buffers;
using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Avalonia.Threading;
using RadioMaker.Core.Abstractions;
using RadioMaker.Core.Engine;
using RadioMaker.Core.Logging;
using RMCast.Transport;

namespace RadioMaker.UI.Services;

internal sealed class CastAudioHost : IDisposable
{
    private static readonly TimeSpan PipeTimeout = TimeSpan.FromSeconds(8);
    private readonly CancellationTokenSource _stop = new();
    private readonly Func<(IAudioBus? Bus, string Title)> _getSource;
    private AirCastCapture? _activeCapture;
    private bool _disposed;
    private readonly Task _worker;
    public string PipeName { get; } = $"rmc-{Guid.NewGuid().ToString("N")[..20]}";

    public CastAudioHost(Func<(IAudioBus? Bus, string Title)> getSource, Action<CastLinkStatus>? onStatus = null)
    {
        _getSource = getSource;
        _worker = onStatus is null ? Task.Run(ServeAsync) : Task.WhenAll(
            Task.Run(ServeAsync), Task.Run(() => ListenStatusAsync(onStatus, _stop.Token)));
    }

    private async Task ListenStatusAsync(Action<CastLinkStatus> onStatus, CancellationToken token)
    {
        CastLinkStatus last = default;
        try
        {
            byte[] frame = new byte[CastLinkStatus.FrameSize];
            while (!token.IsCancellationRequested)
            {
                using var pipe = new NamedPipeServerStream(CastLinkStatus.PipeName(PipeName),
                    PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                try
                {
                    while (true)
                    {
                        await pipe.ReadExactlyAsync(frame, token).ConfigureAwait(false);
                        if (!CastLinkStatus.TryDecode(frame, out var status)) break;
                        last = status;
                        onStatus(status);
                    }
                }
                catch (IOException) { }

                if (last.State is CastLinkState.Streaming or CastLinkState.Connecting or CastLinkState.Retrying)
                {
                    last = last with { State = CastLinkState.Error };
                    onStatus(last);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            AppLogger.Error("RMCAST", "RMCast status pipe failed.", ex);
            onStatus(last with { State = CastLinkState.Error });
        }
    }

    private async Task ServeAsync()
    {
        var token = _stop.Token;
        try
        {
            while (!token.IsCancellationRequested)
            {
                using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.Out, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                try
                {
                    await StreamAsync(pipe, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException or ChannelClosedException or TimeoutException)
                {
                    // The client reconnects when Air or its server becomes available again.
                    await Task.Delay(250, token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            AppLogger.Error("RMCAST", "Air audio pipe failed.", ex);
        }
    }

    private async Task StreamAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        AirCastCapture? capture = null;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        try
        {
            var source = await Dispatcher.UIThread.InvokeAsync(() =>
            {
                token.ThrowIfCancellationRequested();
                var current = _getSource();
                capture = _activeCapture = AirCastCapture.Attach(current.Bus);
                return current;
            });
            if (capture is null) return;

            byte[] header = new byte[sizeof(int)];
            deadline.CancelAfter(PipeTimeout);
            await WriteHeaderAsync(pipe, header, capture.SampleRate, deadline.Token).ConfigureAwait(false);
            string lastTitle = string.Empty;
            long lastCheck = Environment.TickCount64;
            while (true)
            {
                deadline.CancelAfter(PipeTimeout);
                if (Environment.TickCount64 - lastCheck >= 700)
                {
                    source = await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        var current = _getSource();
                        if (!capture.Matches(current.Bus)) throw new IOException("Air device changed.");
                        return current;
                    });
                    lastCheck = Environment.TickCount64;
                }
                if (source.Title != lastTitle)
                {
                    lastTitle = source.Title;
                    // A single space carries a blank title without a zero-length frame.
                    string title = lastTitle.Length == 0 ? " " : lastTitle;
                    int count = Math.Min(title.Length, AirPipeProtocol.MaxTitleBytes / 3);
                    byte[] titleBytes = Encoding.UTF8.GetBytes(title.AsSpan(0, count).ToString());
                    await WriteHeaderAsync(pipe, header, -titleBytes.Length, deadline.Token).ConfigureAwait(false);
                    await pipe.WriteAsync(titleBytes, deadline.Token).ConfigureAwait(false);
                }

                var block = await capture.ReadAsync(deadline.Token).ConfigureAwait(false);
                try
                {
                    await WriteHeaderAsync(pipe, header, block.Length, deadline.Token).ConfigureAwait(false);
                    await pipe.WriteAsync(block.Buffer.AsMemory(0, block.Length), deadline.Token).ConfigureAwait(false);
                }
                finally { ArrayPool<byte>.Shared.Return(block.Buffer); }
            }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new TimeoutException("RMCast Air pipe stalled.");
        }
        finally
        {
            if (capture is not null)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    capture.Dispose();
                    if (ReferenceEquals(_activeCapture, capture)) _activeCapture = null;
                });
                capture.ReturnPendingBlocks();
            }
        }
    }

    private static ValueTask WriteHeaderAsync(Stream stream, byte[] header, int value, CancellationToken token)
    {
        BinaryPrimitives.WriteInt32LittleEndian(header, value);
        return stream.WriteAsync(header.AsMemory(), token);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _stop.Cancel();
        _activeCapture?.Dispose();
        _activeCapture = null;
        _ = _worker.ContinueWith(_ => _stop.Dispose(), TaskScheduler.Default);
    }
}
