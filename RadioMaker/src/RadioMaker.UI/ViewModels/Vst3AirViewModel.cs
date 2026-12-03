using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RadioMaker.Core.Abstractions;
using RadioMaker.Core.Engine;
using RadioMaker.Core.Logging;
using RadioMaker.UI.Configuration;
using RadioMaker.UI.Localization;
using RadioMaker.UI.Services;

namespace RadioMaker.UI.ViewModels;

public sealed class Vst3AirPlugin(string path)
{
    public string Path { get; } = path;
    public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
    internal Vst3EffectState? State { get; set; }
}

public sealed record Vst3LiveEffect(int Index, Vst3AirPlugin Plugin)
{
    public string Name => $"{Index + 1}. {Plugin.Name}";
}

public sealed partial class Vst3AirViewModel : ViewModelBase, IDisposable
{
    private readonly ModuleRoutingService _routing;
    private readonly Vst3AirSettingsStore _settings;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly DispatcherTimer _monitor = new() { Interval = TimeSpan.FromSeconds(1) };
    private Vst3AirProcessor? _processor;
    private string? _editorPipe;
    private Vst3AirPlugin[] _appliedEffects = [];
    private Vst3AirSettings _applied = new([], false);
    private IAudioBus? _target;
    private int _device;
    private bool _started;
    private bool _disposed;
    private string _audioStatus = "Inactive";
    private string _catalogStatus = "Scanning";
    private string? _editStatus;
    private int _rejected;

    public int MaximumEffects => Vst3AirProcessor.MaximumEffects;
    public string PluginDirectory => _settings.PluginDirectory;
    public ObservableCollection<Vst3AirPlugin> Plugins { get; } = new();
    public ObservableCollection<Vst3AirPlugin> Chain { get; } = new();
    public string AudioStatus => LocalizationService.GetString("Loc.Vst3Air." + _audioStatus);
    public string CatalogStatus => string.Format(LocalizationService.GetString("Loc.Vst3Air." + _catalogStatus),
        Plugins.Count, _rejected);
    public string? EditStatus => _editStatus is { } status ? LocalizationService.GetString("Loc.Vst3Air." + status) : null;
    public bool HasLiveEffects => LiveEffects.Count > 0;
    public bool IsBridgeAvailable { get; } = Vst3PreviewEffect.IsBridgeInstalled;

    [NotifyPropertyChangedFor(nameof(HasLiveEffects))]
    [ObservableProperty] private IReadOnlyList<Vst3LiveEffect> _liveEffects = [];
    [ObservableProperty] private Vst3AirPlugin? _selectedPlugin;
    [NotifyCanExecuteChangedFor(nameof(EditEffectCommand))]
    [ObservableProperty] private Vst3AirPlugin? _selectedEffect;
    [ObservableProperty] private bool _bypass;
    [NotifyCanExecuteChangedFor(nameof(EditEffectCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    [ObservableProperty] private bool _isApplying;
    [ObservableProperty] private bool _isScanning;
    [NotifyCanExecuteChangedFor(nameof(EditEffectCommand))]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    [ObservableProperty] private bool _isEditing;

    internal Vst3AirViewModel(ModuleRoutingService routing, Vst3AirSettingsStore? settings = null)
    {
        _routing = routing;
        _settings = settings ?? new Vst3AirSettingsStore();
        _monitor.Tick += (_, _) => RefreshAudio();
        LocalizationService.LanguageChanged += OnLanguageChanged;
        _routing.Changed += OnRoutingChanged;
        _routing.BusesListChanged += OnRoutingChanged;
    }

    internal void Start()
    {
        if (_started || _disposed) return;
        _started = true;
        if (!IsBridgeAvailable) return;

        try
        {
            var saved = _settings.Load();
            string[] modules = saved.Chain ?? [];
            for (int i = 0; i < Math.Min(modules.Length, MaximumEffects); i++)
            {
                if (ResolveModule(modules[i]) is { } path)
                    Chain.Add(new Vst3AirPlugin(path) { State = saved.States?.ElementAtOrDefault(i) });
            }
            Bypass = saved.Bypass;
            _applied = GetDraftSettings();
            _appliedEffects = Chain.ToArray();
        }
        catch (Exception ex)
        {
            AppLogger.Warning("VST3", "No se pudo restaurar la configuración VST3 de aire.", ex);
        }
        _monitor.Start();
        RefreshAudio();
        _ = ScanAsync();
    }

    private bool CanScan() => IsBridgeAvailable && !_disposed;

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync()
    {
        if (IsScanning || !CanScan()) return;
        IsScanning = true;
        SetCatalogStatus("Scanning");
        var token = _lifetime.Token;
        try
        {
            var paths = await Task.Run(() => DiscoverPlugins(token), token);
            var ready = new List<Vst3AirPlugin>();
            int rejected = 0;
            foreach (var path in paths)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    await Vst3PreviewProbe.CheckAsync(path, 44100, token);
                    ready.Add(new Vst3AirPlugin(path));
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    rejected++;
                    AppLogger.Warning("VST3", $"No se pudo verificar {Path.GetFileName(path)}.", ex);
                }
            }
            token.ThrowIfCancellationRequested();
            string? selection = SelectedPlugin?.Path;
            Plugins.Clear();
            foreach (var plugin in ready) Plugins.Add(plugin);
            SelectedPlugin = Plugins.FirstOrDefault(plugin => plugin.Path == selection) ?? Plugins.FirstOrDefault();
            _rejected = rejected;
            SetCatalogStatus("CatalogReady");
            AppLogger.Info("VST3", $"Plugins verificados: {ready.Count}. Rechazados: {rejected}.");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            SetCatalogStatus("CatalogFailed");
            AppLogger.Warning("VST3", "No se pudo escanear la carpeta de plugins.", ex);
        }
        finally { IsScanning = false; }
    }

    private string[] DiscoverPlugins(CancellationToken token)
    {
        Directory.CreateDirectory(PluginDirectory);
        var found = new List<string>();
        var pending = new Stack<string>();
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 };
        pending.Push(PluginDirectory);
        while (pending.TryPop(out var directory))
        {
            token.ThrowIfCancellationRequested();
            foreach (var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos("*", options))
            {
                if (entry.Extension.Equals(".vst3", StringComparison.OrdinalIgnoreCase))
                    found.Add(entry.FullName);
                else if (entry is DirectoryInfo && (entry.Attributes & FileAttributes.ReparsePoint) == 0)
                    pending.Push(entry.FullName);
            }
        }
        return found.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(path => path, StringComparer.Ordinal).ToArray();
    }

    [RelayCommand]
    private void Add()
    {
        if (SelectedPlugin is not { } plugin || Chain.Count >= MaximumEffects) return;
        var effect = new Vst3AirPlugin(plugin.Path);
        Chain.Add(effect);
        SelectedEffect = effect;
    }

    [RelayCommand]
    private void Remove()
    {
        if (SelectedEffect is not { } effect) return;
        int index = Chain.IndexOf(effect);
        if (index < 0) return;
        Chain.RemoveAt(index);
        SelectedEffect = index < Chain.Count ? Chain[index] : Chain.LastOrDefault();
    }

    [RelayCommand] private void MoveUp() => Move(-1);
    [RelayCommand] private void MoveDown() => Move(1);

    private void Move(int offset)
    {
        if (SelectedEffect is not { } effect) return;
        int index = Chain.IndexOf(effect);
        int target = index + offset;
        if (index < 0 || target < 0 || target >= Chain.Count) return;
        Chain.Move(index, target);
        SelectedEffect = effect;
    }

    private bool CanEditEffect() => SelectedEffect is not null && CanApply();

    [RelayCommand(CanExecute = nameof(CanEditEffect))]
    private async Task EditEffectAsync()
    {
        if (SelectedEffect is not { } effect || !CanEditEffect()) return;
        if (LiveEffects.FirstOrDefault(entry => ReferenceEquals(entry.Plugin, effect)) is { } live)
        {
            await OpenLiveEditorAsync(live);
            return;
        }
        string? previousStatus = _editStatus;
        IsEditing = true;
        SetEditStatus("Editing");
        var token = _lifetime.Token;
        try
        {
            int actualRate = Vst3AirProcessor.GetDeviceSampleRate(GetAirBus());
            int rate = actualRate is >= 8000 and <= 384000 ? actualRate : 44100;
            var state = await Vst3EditorSession.EditAsync(effect.Path, rate, effect.State, token);
            if (state is not null && Chain.Contains(effect))
            {
                effect.State = state;
                SetEditStatus("ParametersPending");
            }
            else SetEditStatus(previousStatus);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            SetEditStatus("EditFailed");
            AppLogger.Warning("VST3", $"No se pudo editar {effect.Name}.", ex);
        }
        finally { IsEditing = false; }
    }

    internal async Task OpenLiveEditorAsync(Vst3LiveEffect live)
    {
        if (!CanApply() || _editorPipe is not { } pipe || _processor is not { WorkerFailed: false } processor ||
            !LiveEffects.Contains(live)) return;

        IsEditing = true;
        string? previousStatus = _editStatus;
        SetEditStatus("EditingLive");
        var token = _lifetime.Token;
        try
        {
            var state = await Vst3LiveEditor.OpenAsync(pipe, processor.WorkerProcessId, live.Index, token);
            if (!ReferenceEquals(_processor, processor) || state is null) return;
            var states = new Vst3EffectState?[_applied.Chain.Length];
            _applied.States?.CopyTo(states, 0);
            states[live.Index] = state;
            _applied = _applied with { States = states };
            live.Plugin.State = state;
            _settings.Save(_applied);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception) when (!ReferenceEquals(_processor, processor)) { }
        catch (Exception ex)
        {
            previousStatus = "EditFailed";
            AppLogger.Warning("VST3", $"No se pudo completar la edición en vivo de {live.Plugin.Name}.", ex);
        }
        finally
        {
            SetEditStatus(previousStatus);
            IsEditing = false;
        }
    }

    private bool CanApply() => IsBridgeAvailable && !IsApplying && !IsEditing && !_disposed;

    private Vst3AirSettings GetDraftSettings() => new(
        Chain.Select(effect => RelativePath(effect.Path)).ToArray(), Bypass, Chain.Select(effect => effect.State).ToArray());

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        if (!CanApply()) return;
        var settings = GetDraftSettings();
        try { _settings.Save(settings); }
        catch (Exception ex)
        {
            SetAudioStatus("SaveFailed");
            AppLogger.Warning("VST3", "No se pudo guardar la cadena VST3 de aire.", ex);
            return;
        }
        bool sameChain = settings.Chain.SequenceEqual(_applied.Chain) &&
                         (settings.States ?? []).SequenceEqual(_applied.States ?? []);
        _applied = settings;
        _appliedEffects = Chain.ToArray();
        SetEditStatus(null);
        var bus = GetAirBus();
        if (sameChain && ReferenceEquals(bus, _target) && bus?.ResolvedDeviceIndex == _device &&
            _processor is { IsAttached: true, WorkerFailed: false } running)
        {
            running.Bypass = settings.Bypass;
            LiveEffects = _appliedEffects.Select((effect, index) => new Vst3LiveEffect(index, effect)).ToArray();
            SetAudioStatus(settings.Bypass ? "Bypassed" : "Active");
            return;
        }
        await ConfigureAudioAsync(bus);
    }

    private IAudioBus? GetAirBus() => _routing.AvailableBuses.FirstOrDefault(bus => bus.Id == _routing.AirBusId);

    private void OnRoutingChanged(object? sender, EventArgs e)
    {
        if (_started && IsBridgeAvailable) RefreshAudio();
    }

    private void RefreshAudio()
    {
        if (_disposed || IsApplying || _applied.Chain.Length == 0) return;
        var bus = GetAirBus();
        if (!ReferenceEquals(bus, _target) || (bus?.ResolvedDeviceIndex ?? -1) != _device ||
            _processor is { IsAttached: false })
        {
            _ = ConfigureAudioAsync(bus);
            return;
        }
        if (_processor is not { } processor) return;
        processor.CheckWorker();
        if (processor.WorkerFailed && _audioStatus != "WorkerFailed")
        {
            LiveEffects = [];
            AppLogger.Warning("VST3", "El proceso VST3 de aire dejó de responder. Continúa el audio original.");
        }
        SetAudioStatus(processor.WorkerFailed ? "WorkerFailed" : processor.Bypass ? "Bypassed" :
            processor.IsFallingBack ? "Fallback" : "Active");
    }

    private async Task ConfigureAudioAsync(IAudioBus? bus)
    {
        IsApplying = true;
        _target = bus;
        _device = bus?.ResolvedDeviceIndex ?? -1;
        _processor?.Dispose();
        _processor = null;
        _editorPipe = null;
        LiveEffects = [];
        DirectoryInfo? scratch = null;
        try
        {
            if (_applied.Chain.Length == 0)
            {
                SetAudioStatus("Inactive");
                return;
            }
            if (bus is not { IsInitialized: true })
            {
                SetAudioStatus("NoDevice");
                return;
            }
            SetAudioStatus("Loading");
            string[] paths = _applied.Chain.Select(path => ResolveModule(path) ?? throw new InvalidDataException(path)).ToArray();
            string editorPipe = Guid.NewGuid().ToString("N");
            var token = _lifetime.Token;
            string? statePath = null;
            if (_applied.States is { } states && states.Any(state => state is not null))
            {
                scratch = Directory.CreateTempSubdirectory("radiomaker-vst3-air-state-");
                statePath = Path.Combine(scratch.FullName, "chain.json");
                await Vst3EditorSession.WriteStateAsync(statePath, states, token);
            }
            var processor = await Vst3AirProcessor.AttachAsync(bus,
                (input, output, rate) => Vst3PreviewProbe.StartAirWorker(input, output, rate, paths, statePath, editorPipe), token);
            if (token.IsCancellationRequested || !ReferenceEquals(GetAirBus(), bus) || bus.ResolvedDeviceIndex != _device)
            {
                processor.Dispose();
                return;
            }
            processor.Bypass = _applied.Bypass;
            _processor = processor;
            _editorPipe = editorPipe;
            LiveEffects = _appliedEffects.Select((effect, index) => new Vst3LiveEffect(index, effect)).ToArray();
            SetAudioStatus(processor.Bypass ? "Bypassed" : "Active");
            AppLogger.Info("VST3", $"Cadena de aire en {bus.DeviceDisplayName}: {string.Join(", ", paths.Select(Path.GetFileName))}.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception ex)
        {
            SetAudioStatus("Unavailable");
            AppLogger.Warning("VST3", "No se pudo activar la cadena de aire. Continúa el audio original.", ex);
        }
        finally
        {
            try { scratch?.Delete(recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            IsApplying = false;
        }
    }

    private string RelativePath(string path) => Path.GetRelativePath(PluginDirectory, path);

    private string? ResolveModule(string? relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) ||
            !Path.GetExtension(relative).Equals(".vst3", StringComparison.OrdinalIgnoreCase))
            return null;
        try
        {
            var absolute = Path.GetFullPath(relative, PluginDirectory);
            var normalized = RelativePath(absolute);
            return normalized == ".." || normalized.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                ? null : absolute;
        }
        catch (ArgumentException) { return null; }
    }

    private void SetAudioStatus(string status)
    {
        if (status == _audioStatus) return;
        _audioStatus = status;
        OnPropertyChanged(nameof(AudioStatus));
    }

    private void SetCatalogStatus(string status)
    {
        _catalogStatus = status;
        OnPropertyChanged(nameof(CatalogStatus));
    }

    private void SetEditStatus(string? status)
    {
        _editStatus = status;
        OnPropertyChanged(nameof(EditStatus));
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(AudioStatus));
        OnPropertyChanged(nameof(CatalogStatus));
        OnPropertyChanged(nameof(EditStatus));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lifetime.Cancel();
        _monitor.Stop();
        _processor?.Dispose();
        LocalizationService.LanguageChanged -= OnLanguageChanged;
        _routing.Changed -= OnRoutingChanged;
        _routing.BusesListChanged -= OnRoutingChanged;
        _lifetime.Dispose();
    }
}
