using System.Diagnostics;
using RMCast.Core;

namespace RMCast.UI;

public sealed partial class MainWindow
{
    private readonly Stopwatch _airTime = new();
    private int _elapsedSeconds;
    private CancellationTokenSource? _polling;
    private Audience _audience;
    private int? _sessionPeak;

    private void UpdateAudienceSession(bool sending, bool busy)
    {
        if (sending && _polling is null)
        {
            _airTime.Start();
            _polling = new CancellationTokenSource();
            _ = PollAudienceAsync(_preferences.Settings, _polling.Token);
        }
        else if (!sending)
        {
            _polling?.Cancel();
            _polling?.Dispose();
            _polling = null;
            _airTime.Stop();
            _audience = default;
            // Preserve the peak and active time through automatic retries only.
            if (!busy || _session?.IsCancellationRequested == true)
            {
                _airTime.Reset();
                _sessionPeak = null;
            }
        }
        DisplayElapsed();
        DisplayAudience();
    }

    private async Task PollAudienceAsync(CastSettings settings, CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
            do
            {
                var sample = await Task.Run(() => Audience.ReadAsync(settings, token), token);
                if (token.IsCancellationRequested) return;
                _audience = sample;
                if (sample.Listeners is int count)
                    _sessionPeak = Math.Max(_sessionPeak ?? 0, count);
                DisplayAudience();
                PublishLinkStatus();
            } while (await timer.WaitForNextTickAsync(token));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private void DisplayElapsed()
    {
        _elapsedSeconds = (int)_airTime.Elapsed.TotalSeconds;
        ElapsedValue.Text = $"{_elapsedSeconds / 3600:00}:{_elapsedSeconds / 60 % 60:00}:{_elapsedSeconds % 60:00}";
    }

    private void DisplayAudience()
    {
        ListenersValue.Text = _audience.Listeners?.ToString() ?? "—";
        PeakValue.Text = _sessionPeak?.ToString() ?? "—";
        CapacityValue.Text = _audience.Capacity?.ToString() ?? "—";
        Occupancy.IsVisible = _audience.Listeners.HasValue && _audience.Capacity.HasValue;
        Occupancy.Value = Math.Min(100, 100d * (_audience.Listeners ?? 0) / (_audience.Capacity ?? 1));
    }
}
