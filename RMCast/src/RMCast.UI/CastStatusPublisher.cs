using System.IO.Pipes;
using System.Threading.Channels;
using RMCast.Transport;

namespace RMCast.UI;

internal sealed class CastStatusPublisher : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly Channel<CastLinkStatus> _updates = Channel.CreateBounded<CastLinkStatus>(
        new BoundedChannelOptions(1) { SingleReader = true, SingleWriter = true, FullMode = BoundedChannelFullMode.DropOldest });
    private readonly Task _worker;

    public CastStatusPublisher(string airPipe)
    {
        _worker = Task.Run(() => SendAsync(CastLinkStatus.PipeName(airPipe), _stop.Token));
    }

    public void Publish(CastLinkStatus status) => _updates.Writer.TryWrite(status);

    private async Task SendAsync(string name, CancellationToken token)
    {
        NamedPipeClientStream? pipe = null;
        try
        {
            await foreach (var status in _updates.Reader.ReadAllAsync(token).ConfigureAwait(false))
            {
                try
                {
                    if (pipe is null)
                    {
                        pipe = new NamedPipeClientStream(".", name, PipeDirection.Out,
                            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                        await pipe.ConnectAsync(1200, token).ConfigureAwait(false);
                    }
                    await pipe.WriteAsync(status.Encode(), token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
                {
                    pipe?.Dispose();
                    pipe = null;
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { pipe?.Dispose(); }
    }

    public void Dispose()
    {
        _updates.Writer.TryComplete();
        _stop.Cancel();
        _ = _worker.ContinueWith(_ => _stop.Dispose(), TaskScheduler.Default);
    }
}
