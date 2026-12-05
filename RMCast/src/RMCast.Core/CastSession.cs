using System.Text;
using ManagedBass;
using ManagedBass.Enc;
using RMCast.Transport;

namespace RMCast.Core;

public sealed record InputDevice(int Index, string Name);
public sealed record CastStatus(string Key, string? Detail = null);
internal sealed class CastFailure(string key, Errors error) : Exception
{
    public string Key { get; } = key;
    public Errors Error { get; } = error;
}

public static class CastSession
{
    private const int SendTimeoutMs = 5000;
    public static bool IsAvailable => NativeAudio.IsAvailable;

    public static IReadOnlyList<InputDevice> ListInputs()
    {
        var devices = new List<InputDevice>();
        if (!IsAvailable) return devices;
        for (int i = 0; Bass.RecordGetDeviceInfo(i, out var info); i++)
        {
            if (info.IsEnabled)
                devices.Add(new InputDevice(i, info.Name));
        }
        return devices;
    }

    public static Task RunAsync(CastSettings settings, string password, string? airPipe,
        int inputDevice, IProgress<CastStatus> status, CancellationToken cancellationToken, CastMeter? meter = null)
        => Task.Run(() => Run(settings, password, airPipe, inputDevice, status, meter, cancellationToken));

    private static void Run(CastSettings settings, string password, string? airPipe, int inputDevice,
        IProgress<CastStatus> status, CastMeter? meter, CancellationToken token)
    {
        if (token.IsCancellationRequested) return;
        if (!IsAvailable)
        {
            status.Report(new("NativeUnavailable"));
            return;
        }
        string? error = settings.ValidationError();
        if (error is not null || string.IsNullOrEmpty(password) || password.Any(char.IsControl))
        {
            status.Report(new(error ?? "InvalidPassword"));
            return;
        }
        if (!Bass.Init(0))
        {
            status.Report(new("NativeUnavailable", Bass.LastError.ToString()));
            return;
        }

        try
        {
            Bass.Configure(Configuration.NetTimeOut, SendTimeoutMs);
            BassEnc.CastTimeout = SendTimeoutMs;
            byte[] buffer = new byte[AirPipeProtocol.MaxAudioBytes];
            int retrySeconds = 2;
            while (!token.IsCancellationRequested)
            {
                bool connected = false;
                try
                {
                    status.Report(new("Connecting"));
                    using AudioSource source = airPipe is null
                        ? new RecordingSource(inputDevice)
                        : new AirSource(airPipe, token);
                    Stream(source, settings, password, buffer, status, () => connected = true, meter, token);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (CastFailure ex) when (ex.Error == Errors.CastDenied || ex.Key == "EncoderUnavailable")
                {
                    status.Report(new(ex.Key, ex.Error.ToString()));
                    return;
                }
                catch (CastFailure ex)
                {
                    status.Report(new("Retrying", ex.Error == Errors.OK ? ex.Key : $"{ex.Key}|{ex.Error}"));
                }
                catch (Exception ex) when (ex is IOException or TimeoutException)
                {
                    status.Report(new("Retrying", "AirUnavailable"));
                }

                if (connected) retrySeconds = 2;
                if (token.WaitHandle.WaitOne(TimeSpan.FromSeconds(retrySeconds))) break;
                retrySeconds = Math.Min(retrySeconds * 2, 15);
            }
        }
        finally { Bass.Free(); }
    }

    private static void Stream(AudioSource source, CastSettings settings, string password, byte[] buffer,
        IProgress<CastStatus> status, Action onConnected, CastMeter? meter, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        int dummy = Bass.CreateStream(source.SampleRate, 2, BassFlags.Decode | BassFlags.Float,
            StreamProcedureType.Dummy);
        if (dummy == 0) throw new CastFailure("EncoderUnavailable", Bass.LastError);

        int encoder = 0;
        Task? titleUpdate = null;
        try
        {
            encoder = NativeAudio.StartMp3(dummy, FormattableString.Invariant($"-b {settings.Bitrate} --resample 44.1"),
                EncodeFlags.Default, IntPtr.Zero, IntPtr.Zero);
            if (encoder == 0) throw new CastFailure("EncoderUnavailable", Bass.LastError);
            if (!NativeAudio.StartCast(encoder, settings.Endpoint, settings.Credentials(password),
                    "audio/mpeg", settings.Name, 0, 0, 0, 0, settings.Bitrate, 0))
                throw new CastFailure(Bass.LastError == Errors.CastDenied ? "Denied" : "ServerUnavailable", Bass.LastError);

            status.Report(new("WaitingForAudio"));
            long lastSend = Environment.TickCount64;
            long nextCheck = lastSend;
            long sentBytes = 0;
            string? previousTitle = null;
            while (!token.IsCancellationRequested)
            {
                int bytes = source.Read(buffer, token);
                token.ThrowIfCancellationRequested();
                if (BassEnc.EncodeIsActive(encoder) == PlaybackState.Stopped ||
                    (bytes > 0 && !BassEnc.EncodeWrite(encoder, buffer, bytes)))
                    throw new CastFailure("ServerUnavailable", Bass.LastError);

                if (bytes > 0) meter?.AddBlock(buffer.AsSpan(0, bytes));

                long now = Environment.TickCount64;
                if (now >= nextCheck)
                {
                    nextCheck = now + 200;
                    long count = BassEnc.EncodeGetCount(encoder, EncodeCount.Cast);
                    if (count > sentBytes)
                    {
                        if (sentBytes == 0)
                        {
                            onConnected();
                            status.Report(new("Streaming"));
                        }
                        sentBytes = count;
                        lastSend = now;
                    }
                    else if (now - lastSend >= SendTimeoutMs)
                    {
                        throw new CastFailure("NoCastData", Errors.OK);
                    }
                }

                // Metadata updates may wait for a separate HTTP response from
                // the server. Keep reading and encoding PCM while that runs.
                if (sentBytes > 0 && (titleUpdate is null || titleUpdate.IsCompleted) &&
                    source.Title is { } title && title != previousTitle)
                {
                    titleUpdate?.GetAwaiter().GetResult();
                    previousTitle = title;
                    string displayTitle = title.Length == 0 ? settings.Name : title;
                    var encoding = settings.Protocol == CastProtocol.Icecast ? Encoding.Latin1 : Encoding.UTF8;
                    titleUpdate = Task.Run(() => BassEnc.CastSetTitle(encoder,
                        encoding.GetBytes(displayTitle + '\0'), null!));
                }
            }
        }
        finally
        {
            meter?.Clear();
            try { titleUpdate?.GetAwaiter().GetResult(); }
            finally
            {
                if (encoder != 0) BassEnc.EncodeStop(encoder);
                Bass.StreamFree(dummy);
            }
        }
    }
}
