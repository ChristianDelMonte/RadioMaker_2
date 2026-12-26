using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using RMCast.Core;
using RMCast.Transport;

namespace RMCast.UI;

public sealed partial class MainWindow : Window
{
    private readonly string? _airPipe;
    private readonly bool _hosted;
    private readonly bool _nativeAvailable;
    private readonly Process? _parent;
    private readonly CastStatusPublisher? _statusPublisher;
    private CastLinkStatus? _lastPublishedStatus;
    private readonly CastMeter _meter = new();
    private readonly DispatcherTimer _meterTimer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(40)
    };
    private long _clipUntil;
    private long _lastSignalAt;
    private CastPreferences _preferences;
    private CancellationTokenSource? _session;
    private Task? _streaming;
    private bool _parentExited;
    private bool _closing;
    private bool _allowClose;
    private bool _saveFailed;
    private CastStatus _status = new("Idle");

    public MainWindow() : this([]) { }

    internal MainWindow(string[] args)
    {
        _airPipe = Option(args, "--air-pipe");
        _hosted = _airPipe is not null || args.Contains("--from-radiomaker");
        if (_airPipe is not null) _statusPublisher = new CastStatusPublisher(_airPipe);
        _preferences = CastPreferences.Load();
        InitializeComponent();
        InitializeTitleBar();
        _meterTimer.Tick += (_, _) => RefreshMeter();

        var language = _preferences.Language ?? Option(args, "--language") ?? CultureInfo.CurrentUICulture.Name;
        Language.ItemsSource = CastStrings.Languages;
        Language.SelectedItem = CastStrings.ResolveLanguage(language);
        Populate(_preferences.Settings);
        AirSourceLabel.IsVisible = _hosted;
        StandaloneSource.IsVisible = !_hosted;

        try { _nativeAvailable = CastSession.IsAvailable; }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            _nativeAvailable = false;
        }

        if (!_hosted) LoadInputs(_preferences.InputName);
        if (!_nativeAvailable) _status = new("NativeUnavailable");
        else if (_hosted && _airPipe is null) _status = new("AirUnavailable");

        if (_hosted && int.TryParse(Option(args, "--parent"), out int pid) && pid > 0)
        {
            try
            {
                _parent = Process.GetProcessById(pid);
                _parent.Exited += (_, _) => Dispatcher.UIThread.Post(ParentEnded);
                _parent.EnableRaisingEvents = true;
                if (_parent.HasExited) ParentEnded();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { ParentEnded(); }
        }

        Language.SelectionChanged += (_, _) =>
        {
            if (Language.SelectedItem is not CastLanguage selected) return;
            _preferences = _preferences with { Language = selected.Culture.Name };
            SavePreferences();
            Render();
        };
        ThemeButton.Click += (_, _) =>
        {
            _preferences = _preferences with { Theme = IsLightTheme ? "dark" : "light" };
            SavePreferences();
            RenderThemeButton();
            RenderStatus();
        };
        Protocol.SelectionChanged += (_, _) => Render();
        Refresh.Click += (_, _) => LoadInputs((Device.SelectedItem as InputDevice)?.Name);
        Connect.Click += async (_, _) => await ToggleAsync();
        Closing += OnClosing;
        Closed += (_, _) =>
        {
            _meterTimer.Stop();
            _statusPublisher?.Dispose();
            _parent?.Dispose();
        };
        Render();
    }

    private static string? Option(string[] args, string key)
    {
        int index = Array.IndexOf(args, key);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private bool IsIcecast => Protocol.SelectedIndex != 1;
    private bool IsLightTheme => _preferences.Theme == "light";
    private string T(string key) => CastStrings.Get(key, Language.SelectedItem as CastLanguage);

    private void InitializeTitleBar()
    {
        MinimizeButton.Click += (_, _) => WindowState = WindowState.Minimized;
        MaximizeButton.Click += (_, _) => ToggleMaximize();
        CloseButton.Click += (_, _) => Close();
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty) RenderWindowButtons();
        };

        if (OperatingSystem.IsLinux())
        {
            // Keep Avalonia's resize border on Linux and move the window through
            // the window manager without depending on extended client-area support.
            ExtendClientAreaToDecorationsHint = false;
            WindowDecorations = WindowDecorations.BorderOnly;
            WindowDecorationProperties.SetElementRole(TitleDragArea, WindowDecorationsElementRole.None);
            TitleDragArea.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(TitleDragArea).Properties.IsLeftButtonPressed) return;
                if (e.ClickCount == 2) ToggleMaximize();
                else BeginMoveDrag(e);
                e.Handled = true;
            };
        }
    }

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void SetButtonLabel(Button button, string key)
    {
        string label = T(key);
        ToolTip.SetTip(button, label);
        AutomationProperties.SetName(button, label);
    }

    private void RenderWindowButtons()
    {
        bool maximized = WindowState == WindowState.Maximized;
        MaximizeIcon.IsVisible = !maximized;
        RestoreIcon.IsVisible = maximized;
        ResizeGrips.IsVisible = !OperatingSystem.IsLinux() && WindowState == WindowState.Normal;
        SetButtonLabel(MinimizeButton, "MinimizeWindow");
        SetButtonLabel(MaximizeButton, maximized ? "RestoreWindow" : "MaximizeWindow");
        SetButtonLabel(CloseButton, "CloseWindow");
    }

    private void RenderThemeButton()
    {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = IsLightTheme ? ThemeVariant.Light : ThemeVariant.Dark;

        SunIcon.IsVisible = !IsLightTheme;
        MoonIcon.IsVisible = IsLightTheme;
        SetButtonLabel(ThemeButton, IsLightTheme ? "SwitchToDark" : "SwitchToLight");
    }

    private void Populate(CastSettings settings)
    {
        Protocol.SelectedIndex = settings.Protocol == CastProtocol.Shoutcast ? 1 : 0;
        Host.Text = settings.Host;
        Port.Text = settings.Port.ToString(CultureInfo.InvariantCulture);
        Mount.Text = settings.Mount;
        StreamId.Text = settings.StreamId;
        User.Text = settings.User;
        StreamName.Text = settings.Name;
        Bitrate.ItemsSource = new[] { 64, 96, 128, 160, 192, 256, 320 }.Select(n => $"{n} kbps").ToArray();
        Bitrate.SelectedItem = $"{settings.Bitrate} kbps";
        if (Bitrate.SelectedIndex < 0) Bitrate.SelectedItem = "128 kbps";
    }

    private void LoadInputs(string? selected)
    {
        if (!_nativeAvailable) return;
        try
        {
            var inputs = CastSession.ListInputs().ToList();
            inputs.Insert(0, new InputDevice(-1, T("DefaultInput")));
            Device.ItemsSource = inputs;
            Device.DisplayMemberBinding = new Avalonia.Data.Binding(nameof(InputDevice.Name));
            Device.SelectedItem = inputs.FirstOrDefault(input => input.Name == selected) ?? inputs[0];
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            _status = new("NativeUnavailable");
            Render();
        }
    }

    private async Task ToggleAsync()
    {
        if (_session is not null)
        {
            _session.Cancel();
            Report(new("Stopping"));
            return;
        }

        var settings = ReadSettings();
        string password = Password.Text ?? "";
        string? error = settings.ValidationError();
        if (error is null && (password.Length == 0 || password.Any(char.IsControl)))
            error = "InvalidPassword";

        if (error is not null)
        {
            Report(new(error));
            return;
        }

        var input = Device.SelectedItem as InputDevice;
        _preferences = _preferences with { Settings = settings, InputName = input is { Index: >= 0 } ? input.Name : null };
        SavePreferences();

        using var session = new CancellationTokenSource();
        _session = session;
        Report(new("Connecting"));
        var progress = new Progress<CastStatus>(status =>
        {
            if (ReferenceEquals(_session, session) && !session.IsCancellationRequested)
                Report(status);
        });

        try
        {
            _streaming = CastSession.RunAsync(settings, password, _airPipe, input?.Index ?? -1, progress, session.Token, _meter);
            await _streaming;
            if (session.IsCancellationRequested) Report(new(_parentExited ? "ParentExited" : "Idle"));
        }
        catch (Exception ex)
        {
            Report(new("Unexpected", ex.GetType().Name));
        }
        finally
        {
            _streaming = null;
            _session = null;
            Render();
        }
    }

    private CastSettings ReadSettings()
    {
        int.TryParse(Port.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int port);
        string rate = (Bitrate.SelectedItem as string ?? "").Split(' ')[0];
        int.TryParse(rate, NumberStyles.None, CultureInfo.InvariantCulture, out int bitrate);
        return new(IsIcecast ? CastProtocol.Icecast : CastProtocol.Shoutcast,
            Host.Text?.Trim() ?? "", port, Mount.Text?.Trim() ?? "", StreamId.Text?.Trim() ?? "",
            User.Text?.Trim() ?? "", StreamName.Text?.Trim() ?? "", bitrate);
    }

    private void SavePreferences() => _saveFailed = !_preferences.Save();

    private void ParentEnded()
    {
        _parentExited = true;
        _session?.Cancel();
        _status = new("ParentExited");
        Render();
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose) return;
        if (_closing)
        {
            e.Cancel = true;
            return;
        }

        var settings = ReadSettings();
        if (settings.ValidationError() is null)
        {
            var input = Device.SelectedItem as InputDevice;
            _preferences = _preferences with { Settings = settings, InputName = input is { Index: >= 0 } ? input.Name : null };
            SavePreferences();
        }

        if (_streaming is not { } running) return;
        e.Cancel = true;
        _closing = true;
        _session?.Cancel();
        Report(new("Stopping"));
        try { await running; }
        catch (Exception) { /* The session handler reports the failure. */ }
        _allowClose = true;
        Close();
    }

    private void Report(CastStatus status)
    {
        _status = status;
        RenderStatus();
    }

    private void Render()
    {
        RenderThemeButton();
        RenderWindowButtons();
        Title = TitleLabel.Text = T("WindowTitle");
        AudienceTitle.Text = T("Audience");
        ListenersLabel.Text = T("Listeners");
        PeakLabel.Text = T("SessionPeak");
        CapacityLabel.Text = T("Capacity");
        ElapsedLabel.Text = T("Elapsed");
        AutomationProperties.SetName(Language, T("Language"));
        SourceLabel.Text = T("Source");
        AirSourceLabel.Text = T("Air");
        Refresh.Content = T("Refresh");
        ServerLabel.Text = T("Server");
        ProtocolLabel.Text = T("Protocol");
        HostLabel.Text = T("Host");
        PortLabel.Text = T("Port");
        TargetLabel.Text = T(IsIcecast ? "Mount" : "StreamId");
        Mount.IsVisible = IsIcecast;
        StreamId.IsVisible = !IsIcecast;
        UserLabel.Text = T("User");
        User.PlaceholderText = IsIcecast ? "source" : T("Optional");
        PasswordLabel.Text = T("Password");
        StreamNameLabel.Text = T("StreamName");
        BitrateLabel.Text = T("Bitrate");
        AutomationProperties.SetName(Device, T("Source"));
        AutomationProperties.SetName(Refresh, T("Refresh"));
        AutomationProperties.SetName(Protocol, T("Protocol"));
        AutomationProperties.SetName(Host, T("Host"));
        AutomationProperties.SetName(Port, T("Port"));
        AutomationProperties.SetName(Mount, T("Mount"));
        AutomationProperties.SetName(StreamId, T("StreamId"));
        AutomationProperties.SetName(User, T("User"));
        AutomationProperties.SetName(Password, T("Password"));
        AutomationProperties.SetName(StreamName, T("StreamName"));
        AutomationProperties.SetName(Bitrate, T("Bitrate"));
        MeterLabel.Text = T("StreamLevel");
        LeftChannelLabel.Text = T("LeftChannelInitial");
        RightChannelLabel.Text = T("RightChannelInitial");
        AutomationProperties.SetName(AudioVu, T("StreamLevel"));
        SignalStatus.Text = T(_hosted ? "NoAirSignal" : "NoInputSignal");

        if (Device.ItemsSource is List<InputDevice> { Count: > 0 } devices && devices[0].Name != T("DefaultInput"))
        {
            int index = Device.SelectedIndex;
            var updated = devices.ToList();
            updated[0] = new InputDevice(-1, T("DefaultInput"));
            Device.ItemsSource = updated;
            Device.SelectedIndex = index;
        }

        RenderStatus();
    }

    private void RenderStatus()
    {
        bool busy = _session is not null;
        bool sending = _status.Key == "Streaming" && _session is { IsCancellationRequested: false };
        ServerForm.IsEnabled = !busy;
        StandaloneSource.IsEnabled = !busy && _nativeAvailable;
        Connect.Content = T(busy ? "Disconnect" : "Connect");
        AutomationProperties.SetName(Connect, T(busy ? "Disconnect" : "Connect"));
        Connect.Classes.Set("cast-disconnect", busy);
        Connect.IsEnabled = _nativeAvailable && !_parentExited && !_closing &&
            (!_hosted || _airPipe is not null) && _session?.IsCancellationRequested != true;

        if (sending)
        {
            if (!_meterTimer.IsEnabled)
            {
                _lastSignalAt = Environment.TickCount64;
                _meterTimer.Start();
            }
        }
        else
        {
            _meterTimer.Stop();
            _ = _meter.ReadPeaks();
            _clipUntil = 0;
            AudioVu.LeftLevel = 0;
            AudioVu.RightLevel = 0;
            AudioVu.ShowClip = false;
            SignalStatus.IsVisible = false;
        }

        string message = T(_status.Key);
        if (_status.Detail is { } detail)
        {
            string[] parts = detail.Split('|', 2);
            message += $" {T(parts[0])}";
            if (parts.Length == 2) message += $" ({parts[1]})";
        }
        Status.Text = message;
        SettingsStatus.IsVisible = _saveFailed;
        SettingsStatus.Text = T("SettingsNotSaved");
        UpdateAudienceSession(sending, busy);
        PublishLinkStatus();
    }

    private void PublishLinkStatus()
    {
        if (_statusPublisher is null) return;

        var state = _status.Key switch
        {
            "Idle" or "ParentExited" => CastLinkState.Disconnected,
            "Connecting" or "WaitingForAudio" => _lastPublishedStatus?.State == CastLinkState.Retrying
                ? CastLinkState.Retrying : CastLinkState.Connecting,
            "Streaming" => CastLinkState.Streaming,
            "Retrying" => CastLinkState.Retrying,
            "Stopping" => CastLinkState.Stopping,
            _ => CastLinkState.Error
        };
        var protocol = state == CastLinkState.Disconnected ? CastLinkProtocol.None :
            IsIcecast ? CastLinkProtocol.Icecast : CastLinkProtocol.Shoutcast;
        var status = new CastLinkStatus(state, protocol, _audience.Listeners, _sessionPeak,
            _audience.Capacity, _elapsedSeconds);
        if (_lastPublishedStatus == status) return;
        _lastPublishedStatus = status;
        _statusPublisher.Publish(status);
    }

    private void RefreshMeter()
    {
        if ((int)_airTime.Elapsed.TotalSeconds != _elapsedSeconds)
        {
            DisplayElapsed();
            PublishLinkStatus();
        }
        var (left, right) = _meter.ReadPeaks();
        long now = Environment.TickCount64;
        if (left >= 1f || right >= 1f) _clipUntil = now + 500;
        if (left >= 0.001f || right >= 0.001f) _lastSignalAt = now;
        AudioVu.LeftLevel = left;
        AudioVu.RightLevel = right;
        AudioVu.ShowClip = now < _clipUntil;
        SignalStatus.IsVisible = now - _lastSignalAt >= 1500;
    }
}
