using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RadioMaker.UI.Controls;
using Avalonia.Platform.Storage;
using RadioMaker.Core.Abstractions;
using RadioMaker.Core.Scheduling;
using RadioMaker.UI.Localization;
using RadioMaker.UI.Services;
using RadioMaker.UI.ViewModels;
using RMCast.Transport;

namespace RadioMaker.UI.Views;

/// -------------
/// Code-behind de la ventana principal.
///
/// Contiene TODOS los handlers referenciados por MainWindow.axaml:
///   - Modulo 1: barra de menu (Archivo / Edicion / Ver / Reproduccion / Ayuda).
///   - Modulo 2: barra de herramientas (transporte, selector de bus, ducking,
///     accesos rapidos a configuracion).
///   - Modulos de dialogo modales (config de audio, buses, VU meter, plugins).
///
/// Los comandos de reproduccion (Play/Pause/Stop) llegan desde la toolbar
/// via binding directo al MainWindowViewModel, no pasan por aca.
/// El toggle de Ducking tambien esta bindeado directo al VM.
/// -------------
public partial class MainWindow : Window
{
    // Indices de las pestañas del TabControl "CenterTabs" del modulo 3.
    private const int TabIndexSpectrum = 0;
    private const int TabIndexEqualizer = 1;
    private const int TabIndexLog = 2;

    // CONSTRUCTOR
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnAccessibilityKeyDown, RoutingStrategies.Tunnel);
        RefreshCastIndicator();
        LocalizationService.LanguageChanged += OnCastLanguageChanged;
        Closed += (_, _) =>
        {
            LocalizationService.LanguageChanged -= OnCastLanguageChanged;
            StopCastHost();
        };

        // En Linux, el metodo de extension no funciona de forma fiable.
        // Se usa la barra nativa del sistema. La barra personalizada se oculta.
        if (OperatingSystem.IsLinux())
        {
            WindowDecorations  = WindowDecorations.Full;
            ExtendClientAreaToDecorationsHint = false;
        }

        // Conectar los botones de la barra personalizada (solo Windows/macOS).
        var minimize = this.FindControl<Button>("MinimizeButton");
        if (minimize is not null)
            minimize.Click += (_, _) => WindowState = WindowState.Minimized;

        var maximize = this.FindControl<Button>("MaximizeButton");
        if (maximize is not null)
            maximize.Click += (_, _) => ToggleMaximize();

        var close = this.FindControl<Button>("CloseButton");
        if (close is not null)
            close.Click += (_, _) => Close();

        // Suscribirse a cambios de estado para actualizar el icono de maximizar.
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty)
            {
                if (DataContext is MainWindowViewModel vm)
                    vm.IsMaximized = WindowState == WindowState.Maximized;
            }
        };
        // Suscribirse a la solicitud de abrir la ventana de configuracion
        // en una seccion concreta (la dispara el panel de clima).
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.OpenSettingsRequested -= OnOpenSettingsRequested;
                vm.OpenSettingsRequested += OnOpenSettingsRequested;

                vm.OpenEmergencySettingsRequested -= OnOpenEmergencySettingsRequested;
                vm.OpenEmergencySettingsRequested += OnOpenEmergencySettingsRequested;

                vm.OpenAutoDjPlannerRequested -= OnOpenAutoDjPlannerRequested;
                vm.OpenAutoDjPlannerRequested += OnOpenAutoDjPlannerRequested;

                vm.ConfirmStopEmergencyRequested -= OnConfirmStopEmergencyRequested;
                vm.ConfirmStopEmergencyRequested += OnConfirmStopEmergencyRequested;
            }
        };
        // Doble clic sobre la barra de titulo -> maximizar/restaurar.
        var titleBar = this.FindControl<Border>("CustomTitleBar");
        if (titleBar is not null)
        {
            titleBar.PointerPressed += (s, e) =>
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

                // No arrastrar si el click fue sobre un boton.
                var source = e.Source as Control;
                if (source is not null)
                {
                    var parent = source.Parent;
                    while (parent is not null)
                    {
                        if (parent is Button) return;
                        parent = (parent as Control)?.Parent;
                    }
                }

                if (e.ClickCount == 2)
                {
                    ToggleMaximize();
                    e.Handled = true;
                }
            };
        }
    }

    // ═════════════════════════════════════════════════════════════════════
    // Ciclo de vida
    // ═════════════════════════════════════════════════════════════════════

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        RadioMaker.Core.Logging.AppLogger.Info("APP", "Cierre de RadioMaker solicitado.");
        if (DataContext is MainWindowViewModel vm)
        {
            try { vm.SaveWorkspace(); }
            catch (Exception ex)
            {
                RadioMaker.Core.Logging.AppLogger.Error("APP SHUTDOWN", "No se pudo guardar el workspace al cerrar la ventana", ex);
            }
        }

        base.OnClosing(e);
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Archivo
    // ═════════════════════════════════════════════════════════════════════

    private async void OnMenuOpenFile(object? sender, RoutedEventArgs e)
    {
        await OpenAudioFileAsync();
    }

    private async void OnMenuSaveActiveTab(object? sender, RoutedEventArgs e)
    {
        await SaveActiveTabInternalAsync(forceDialog: false);
    }

    private async void OnMenuSaveActiveTabAs(object? sender, RoutedEventArgs e)
    {
        await SaveActiveTabInternalAsync(forceDialog: true);
    }

    private async void OnMenuGeneratePlaylist(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        // Buscar una pestaña de Playlist ACTIVA (selected) en el host
        // del centro. Si no hay, creamos una nueva.
        PlaylistEditorViewModel? target =
            vm.TabHostCenter.SelectedTab?.Content as PlaylistEditorViewModel;

        if (target is null)
        {
            // Crear pestaña nueva en el host del centro.
            vm.TabHostCenter.AddPlaylistTabCommand.Execute(null);

            target = vm.TabHostCenter.SelectedTab?.Content as PlaylistEditorViewModel;

            if (target is null)
            {
                vm.SetLocalizedStatus("Loc.Main.Status.CannotCreatePlaylistTab");
                return;
            }
        }

        // Snapshot del estado para el warning.
        bool hasContent = target.TrackCount > 0;

        var genVm = new PlaylistGeneratorWindowViewModel(
            hasExistingContent: hasContent,
            existingTrackCount: target.TrackCount,
            existingPlaylistName: target.PlaylistName);

        var win = new PlaylistGeneratorWindow { DataContext = genVm };

        var ok = await win.ShowDialog<bool>(this);
        if (!ok) return;
        if (!genVm.HasPreview) return;

        // Aplicar al VM target.
        var paths = genVm.PreviewTracks.Select(p => p.FilePath).ToList();
        target.ReplaceTracksFromGenerator(paths);

        vm.SetLocalizedStatus("Loc.Main.Status.PlaylistGenerated", paths.Count);
    }

    private void OnMenuExit(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private async void OnMenuOpenAutoDjClock(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        await OpenAutoDjClockAsync(vm);
    }

    private async void OnOpenAutoDjPlannerRequested(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        await OpenAutoDjClockAsync(vm);
    }

    private async Task OpenAutoDjClockAsync(MainWindowViewModel vm)
    {
        var window = new AutoDjClockWindow
        {
            DataContext = new AutoDjClockWindowViewModel(
                vm.SupportedExtensions,
                vm.TakeAutoDjAirAsync,
                vm.PrepareAutoDjPlaylist)
        };
        await window.ShowDialog(this);
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Archivo > Nuevo
    // ═════════════════════════════════════════════════════════════════════

    private void OnMenuNewTanda(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.TabHost.AddTandaTabCommand.Execute(null);
        vm.SetLocalizedStatus("Loc.Main.Status.SequenceTabCreated");
    }

    private void OnMenuNewScheduled(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.TabHost.AddScheduledTabCommand.Execute(null);
        vm.SetLocalizedStatus("Loc.Main.Status.ScheduledTabCreated");
    }

    private void OnMenuNewPlaylist(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.TabHost.AddPlaylistTabCommand.Execute(null);
        vm.SetLocalizedStatus("Loc.Main.Status.PlaylistTabCreated");
    }

    private void OnMenuNewCart(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        // Los Cart solo se pueden abrir en la zona central.
        vm.TabHostCenter.AddCartTabCommand.Execute(null);
        vm.SetLocalizedStatus("Loc.Main.Status.CartTabCreated");
    }

    private void OnMenuNewNotes(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.TabHost.AddNotesTabCommand.Execute(null);
        vm.SetLocalizedStatus("Loc.Main.Status.NotesTabCreated");
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Archivo > Abrir
    // ═════════════════════════════════════════════════════════════════════

    private async void OnMenuOpenTanda(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var path = await PickFileAsync(
            "Loc.Dialog.OpenSequence.Title",
            "Loc.Dialog.FileType.Sequence",
            new[] { "*" + TandaStore.FileExtension });

        if (string.IsNullOrEmpty(path)) return;

        vm.TabHost.AddTandaTabCommand.Execute(null);

        if (vm.TabHost.SelectedTab?.Content is TandaEditorViewModel tanda)
        {
            tanda.LoadFromFile(path);
            vm.SetLocalizedStatus("Loc.Main.Status.SequenceOpened", Path.GetFileName(path));
        }
    }

    private async void OnMenuOpenScheduled(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var path = await PickFileAsync(
            "Loc.Dialog.OpenScheduledList.Title",
            "Loc.Dialog.FileType.ScheduledList",
            new[] { "*" + ScheduledListStore.FileExtension });

        if (string.IsNullOrEmpty(path)) return;

        vm.TabHost.AddScheduledTabCommand.Execute(null);

        if (vm.TabHost.SelectedTab?.Content is ScheduledListViewModel list)
        {
            list.LoadFromFile(path);
            vm.SetLocalizedStatus("Loc.Main.Status.ScheduledListOpened", Path.GetFileName(path));
        }
    }

    private async void OnMenuOpenPlaylist(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var path = await PickFileAsync(
            "Loc.Dialog.OpenPlaylist.Title",
            "Loc.Dialog.FileType.Playlist",
            new[] { "*" + PlaylistStore.FileExtension });

        if (string.IsNullOrEmpty(path)) return;

        vm.TabHost.AddPlaylistTabCommand.Execute(null);

        if (vm.TabHost.SelectedTab?.Content is PlaylistEditorViewModel playlist)
        {
            playlist.LoadFromFile(path);
            vm.SetLocalizedStatus("Loc.Main.Status.PlaylistOpened", Path.GetFileName(path));
        }
    }

    private async void OnMenuOpenCart(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var path = await PickFileAsync(
            "Loc.Dialog.OpenCartBoard.Title",
            "Loc.Dialog.FileType.CartBoard",
            new[] { "*" + CartBoardStore.FileExtension });

        if (string.IsNullOrEmpty(path)) return;

        // Los Cart solo se pueden abrir en la zona central.
        vm.TabHostCenter.AddCartTabCommand.Execute(null);

        if (vm.TabHostCenter.SelectedTab?.Content is CartBoardViewModel cart)
        {
            cart.LoadFromFile(path);
            vm.SetLocalizedStatus("Loc.Main.Status.CartBoardOpened", Path.GetFileName(path));
        }
    }

    private async void OnMenuOpenNotes(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var path = await PickFileAsync(
            "Loc.Dialog.OpenNote.Title",
            "Loc.Dialog.PlainTextFileType",
            new[] { "*.txt" });

        if (string.IsNullOrEmpty(path)) return;

        vm.TabHost.AddNotesTabCommand.Execute(null);

        if (vm.TabHost.SelectedTab?.Content is NotesEditorViewModel notes)
        {
            notes.OpenFile(path);
            vm.SetLocalizedStatus("Loc.Main.Status.NoteOpened", Path.GetFileName(path));
        }
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Archivo > Guardar (segun pestaña activa)
    // ═════════════════════════════════════════════════════════════════════

    private async void OnMenuSaveTanda(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveTab?.Content is not TandaEditorViewModel tanda) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        await SaveTandaAsync(tanda, topLevel, vm, forceDialog: false);
    }

    private async void OnMenuSaveScheduled(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveTab?.Content is not ScheduledListViewModel list) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        await SaveScheduledListAsync(list, topLevel, vm, forceDialog: false);
    }

    private async void OnMenuSavePlaylist(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveTab?.Content is not PlaylistEditorViewModel playlist) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        await SavePlaylistAsync(playlist, topLevel, vm, forceDialog: false);
    }

    private async void OnMenuSaveCart(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveTab?.Content is not CartBoardViewModel cart) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        await SaveCartAsync(cart, topLevel, vm, forceDialog: false);
    }

    private async void OnMenuSaveNotes(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveTab?.Content is not NotesEditorViewModel notes) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        await SaveNotesAsync(notes, topLevel, vm, forceDialog: false);
    }

    // ═════════════════════════════════════════════════════════════════════
    // Helpers
    // ═════════════════════════════════════════════════════════════════════

    /// -------------
    /// Abre el dialogo nativo de seleccion de archivo y devuelve la ruta
    /// elegida, o null si el usuario cancelo.
    /// -------------
    private async Task<string?> PickFileAsync(string title, string typeName, string[] patterns)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return null;

        var filter = new FilePickerFileType(LocalizationService.GetString(typeName))
        {
            Patterns = patterns
        };

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = LocalizationService.GetString(title),
            AllowMultiple = false,
            FileTypeFilter = new[] { filter, FilePickerFileTypes.All }
        });

        if (files.Count == 0) return null;
        return files[0].TryGetLocalPath();
    }

    /// -------------
    /// Guarda un CartBoard. Si no tiene archivo asignado, abre el dialogo
    /// de "Guardar como...".
    /// -------------
    private static async Task SaveCartAsync(
        CartBoardViewModel cart,
        TopLevel topLevel,
        MainWindowViewModel vm,
        bool forceDialog)
    {
        const string ext = CartBoardStore.FileExtension; // ".rcb"

        if (!forceDialog && !string.IsNullOrEmpty(cart.LoadedFilePath))
        {
            cart.SaveToFile(cart.LoadedFilePath);
            vm.SetLocalizedStatus("Loc.Main.Status.CartBoardSaved", Path.GetFileName(cart.LoadedFilePath));
            return;
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LocalizationService.GetString("Loc.Dialog.SaveCartBoard.Title"),
            SuggestedFileName = SanitizeFileName(cart.BoardName) + ext,
            DefaultExtension = ext.TrimStart('.'),
            FileTypeChoices = new[]
            {
                new FilePickerFileType(LocalizationService.GetString("Loc.Dialog.FileType.CartBoard"))
                {
                    Patterns = new[] { "*" + ext }
                }
            }
        });

        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        cart.SaveToFile(path);
        vm.SetLocalizedStatus("Loc.Main.Status.CartBoardSaved", Path.GetFileName(path));
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Edicion
    // ═════════════════════════════════════════════════════════════════════

    private async void OnMenuEditBlock(object? sender, RoutedEventArgs e)
    {
        await EditSelectedScheduledItemAsync(ScheduledItemKind.Block, "Bloque");
    }

    private async void OnMenuEditTandaItem(object? sender, RoutedEventArgs e)
    {
        await EditSelectedScheduledItemAsync(ScheduledItemKind.Tanda, "Tanda");
    }

    private async void OnMenuEditPlaylistItem(object? sender, RoutedEventArgs e)
    {
        await EditSelectedScheduledItemAsync(ScheduledItemKind.Playlist, "Playlist");
    }

    /// -------------
    /// Abre el editor del item seleccionado en la pestaña de Programados
    /// activa, validando que sea del tipo esperado.
    /// -------------
    private async Task EditSelectedScheduledItemAsync(ScheduledItemKind expectedKind, string label)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.ActiveTab?.Content is not ScheduledListViewModel list) return;
        if (list.SelectedItem is null) return;
        if (list.SelectedItem.Kind != expectedKind) return;

        var editorVm = new ScheduledItemEditorViewModel(list.SelectedItem);
        var win = new ScheduledItemEditorWindow(vm.SupportedExtensions) { DataContext = editorVm };

        var ok = await win.ShowDialog<bool>(this);

        if (ok)
        {
            vm.SetLocalizedStatus("Loc.Main.Status.ScheduledItemUpdated", list.SelectedItem.DisplayTitle);
        }
    }

    private async void OnMenuEditTags(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var filePath = vm.GetSelectedAudioFilePath();
        if (string.IsNullOrEmpty(filePath)) return;
        if (!File.Exists(filePath)) return;

        try
        {
            // Cargar los tags y abrir el editor.
            var fileVm = new AudioFileViewModel(filePath);
            await fileVm.LoadTagsAsync();

            var editorVm = new AudioTagEditorViewModel(fileVm);
            var win = new AudioTagEditorWindow { DataContext = editorVm };

            var ok = await win.ShowDialog<bool>(this);

            if (ok)
                vm.SetLocalizedStatus("Loc.Main.Status.TagsSaved", Path.GetFileName(filePath));
        }
        catch (Exception ex)
        {
            vm.SetLocalizedStatus("Loc.Main.Status.TagsEditError", ex.Message);
        }
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Ver
    // ═════════════════════════════════════════════════════════════════════

    private void OnMenuShowSpectrum(object? sender, RoutedEventArgs e)
        => SelectCenterTab(TabIndexSpectrum);

    private void OnMenuShowEq(object? sender, RoutedEventArgs e)
        => SelectCenterTab(TabIndexEqualizer);

    private void OnMenuShowLog(object? sender, RoutedEventArgs e)
        => SelectCenterTab(TabIndexLog);

    private void OnMenuReloadLog(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        try { vm.PlaybackLog.ReloadSnapshotCommand.Execute(null); } catch { }
        vm.SetLocalizedStatus("Loc.Main.Status.LogReloaded");
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Reproduccion (y toolbar Stop all)
    // ═════════════════════════════════════════════════════════════════════

    private void OnMenuPlay(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.PlayCommand.CanExecute(null))
            vm.PlayCommand.Execute(null);
    }

    private void OnMenuPause(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.PauseCommand.CanExecute(null))
            vm.PauseCommand.Execute(null);
    }

    private void OnMenuStop(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (vm.StopCommand.CanExecute(null))
            vm.StopCommand.Execute(null);
    }

    private void OnMenuStopAll(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        try { vm.StopAllPlayback(); }
        catch (Exception ex) { vm.SetLocalizedStatus("Loc.Main.Status.StopAllError", ex.Message); }
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Complementos
    //
    // Los complementos (RM Wave, RM Voice, RM Cast) son aplicaciones
    // externas que el usuario puede instalar junto a RadioMaker. Se
    // buscan en la carpeta "Complementos" al lado del ejecutable, o en
    // la misma carpeta, o en "complementos" (case-insensitive en Win).
    // ═════════════════════════════════════════════════════════════════════

    private CastAudioHost? _castAudioHost;
    private Process? _castProcess;
    private CastLinkStatus _castStatus;
    private static readonly IBrush CastIdleBrush = Brush.Parse("#94A3B8");
    private static readonly IBrush CastStreamingBrush = Brush.Parse("#16A34A");
    private static readonly IBrush CastFaultBrush = Brush.Parse("#EF4444");

    private void OnCastLanguageChanged(object? sender, EventArgs args) => RefreshCastIndicator();

    private void RefreshCastIndicator()
    {
        string protocol = _castStatus.Protocol switch
        {
            CastLinkProtocol.Icecast => "Icecast",
            CastLinkProtocol.Shoutcast => "SHOUTcast",
            _ => "RMCast"
        };
        string tooltipKey = _castStatus.State switch
        {
            CastLinkState.Connecting => "Loc.Toolbar.Cast.Connecting",
            CastLinkState.Streaming => "Loc.Toolbar.Cast.Streaming",
            CastLinkState.Retrying => "Loc.Toolbar.Cast.Retrying",
            CastLinkState.Error => "Loc.Toolbar.Cast.Error",
            CastLinkState.Stopping => "Loc.Toolbar.Cast.Stopping",
            _ => "Loc.Toolbar.Cast.Disconnected"
        };
        bool streaming = _castStatus.State == CastLinkState.Streaming;
        string listeners = _castStatus.Listeners?.ToString() ?? "—";
        CastIndicatorText.Text = streaming ? $"{protocol} · {listeners}" : protocol;
        CastIndicatorLed.Fill = _castStatus.State switch
        {
            CastLinkState.Streaming => CastStreamingBrush,
            CastLinkState.Retrying or CastLinkState.Error => CastFaultBrush,
            _ => CastIdleBrush
        };
        string description = $"{protocol} · {LocalizationService.GetString(tooltipKey)}";
        if (streaming)
        {
            int seconds = _castStatus.Seconds;
            description += "\n" + string.Format(LocalizationService.GetString("Loc.Toolbar.Cast.Audience"),
                listeners, _castStatus.Peak?.ToString() ?? "—", _castStatus.Capacity?.ToString() ?? "—",
                $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}");
        }
        ToolTip.SetTip(CastIndicator, description);
        Avalonia.Automation.AutomationProperties.SetName(CastIndicator,
            LocalizationService.GetString("Loc.Accessibility.OpenCast"));
        Avalonia.Automation.AutomationProperties.SetHelpText(CastIndicator, description);
    }

    private TabItemViewModel? _keyboardPlaylistTab;
    private TabHostViewModel? _keyboardPlaylistHost;

    private void OnAccessibilityKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || DataContext is not MainWindowViewModel vm) return;
        if (e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.None)
        {
            var first = MainMenu.Items.OfType<MenuItem>().FirstOrDefault();
            if (first is null) return;
            first.Focus();
            first.IsSubMenuOpen = true;
            e.Handled = true;
            return;
        }

        var modifiers = e.KeyModifiers;
        bool primary = OperatingSystem.IsMacOS()
            ? modifiers == (KeyModifiers.Meta | KeyModifiers.Shift)
            : modifiers == (KeyModifiers.Control | KeyModifiers.Shift);
        if (!primary) return;

        if (e.Key == Key.C)
        {
            OnMenuLaunchRMCast(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.P)
        {
            var playlists = new[] { vm.TabHost, vm.TabHostCenter, vm.TabHostRight }
                .SelectMany(host => host.Tabs
                    .Where(tab => tab.Content is PlaylistEditorViewModel)
                    .Select(tab => (Host: host, Tab: tab))).ToList();
            if (playlists.Count == 0)
            {
                vm.SetLocalizedStatus("Loc.Accessibility.NoPlaylist");
                e.Handled = true;
                return;
            }
            int current = playlists.FindIndex(p => ReferenceEquals(p.Tab, _keyboardPlaylistTab));
            var target = playlists[(current + 1) % playlists.Count];
            _keyboardPlaylistHost = target.Host;
            _keyboardPlaylistTab = target.Tab;
            target.Host.SelectedTab = target.Tab;
            Dispatcher.UIThread.Post(() =>
            {
                this.GetVisualDescendants().OfType<AccessibleActionBorder>()
                    .FirstOrDefault(c => ReferenceEquals(c.DataContext, target.Tab))?.Focus();
            }, DispatcherPriority.Background);
            e.Handled = true;
        }
        else if (e.Key is Key.Enter or Key.X)
        {
            if (_keyboardPlaylistHost is { } host && _keyboardPlaylistTab is { } tab &&
                host.SelectedTab == tab &&
                tab.Content is PlaylistEditorViewModel playlist && host.Tabs.Contains(tab))
            {
                if (e.Key == Key.X && playlist.StopPlaybackCommand.CanExecute(null))
                    playlist.StopPlaybackCommand.Execute(null);
                else if (e.Key == Key.Enter && playlist.StartPlaybackCommand.CanExecute(null))
                    playlist.StartPlaybackCommand.Execute(null);
            }
            else
            {
                vm.SetLocalizedStatus("Loc.Accessibility.NoPlaylist");
            }
            e.Handled = true;
        }
    }

    private void OnMenuLaunchRMWave(object? sender, RoutedEventArgs e)
        => LaunchComplement("RMWave", "RM Wave")?.Dispose();

    private void OnMenuLaunchRMVoice(object? sender, RoutedEventArgs e)
        => LaunchComplement("RMVoice", "RM Voice")?.Dispose();

    private void OnMenuLaunchRMCast(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (_castProcess is { HasExited: false })
        {
            vm.SetLocalizedStatus("Loc.Main.Status.AddonRunning", "RMCast");
            return;
        }

        StopCastHost();
        CastAudioHost? host = null;
        host = new CastAudioHost(() =>
        {
            string air = vm.Routing.AirBusId;
            string title = vm.IsNowPlayingActive &&
                string.Equals(vm.NowPlayingChannel?.BusId, air, StringComparison.OrdinalIgnoreCase)
                ? string.Join(" — ", new[] { vm.NowPlayingArtist, vm.NowPlayingTitle }
                    .Where(s => !string.IsNullOrWhiteSpace(s)))
                : string.Empty;
            return (vm.AudioEngine.GetBus(air), title);
        }, status => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_castAudioHost, host)) return;
            _castStatus = status;
            RefreshCastIndicator();
        }));
        _castProcess = LaunchComplement("RMCast", "RMCast", "--air-pipe", host.PipeName,
            "--parent", Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "--language", LocalizationService.CurrentLanguage);

        if (_castProcess is null) host.Dispose();
        else
        {
            _castAudioHost = host;
            var process = _castProcess;
            process.Exited += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (!ReferenceEquals(_castProcess, process)) return;
                var status = _castStatus;
                bool failed = process.ExitCode != 0;
                StopCastHost();
                if (failed)
                {
                    _castStatus = status with { State = CastLinkState.Error };
                    RefreshCastIndicator();
                }
            });
            process.EnableRaisingEvents = true;
        }
    }

    internal void StopCastHost()
    {
        _castAudioHost?.Dispose();
        _castAudioHost = null;
        _castProcess?.Dispose();
        _castProcess = null;
        _castStatus = default;
        RefreshCastIndicator();
    }

    /// -------------
    /// Busca y lanza un complemento externo. Busca el ejecutable en varias
    /// ubicaciones posibles (con subcarpeta "Complementos" en español o
    /// ingles, o en el mismo directorio que RadioMaker.exe).
    /// -------------
    private Process? LaunchComplement(string baseName, string displayName, params string[] arguments)
    {
        if (DataContext is not MainWindowViewModel vm) return null;

        string exeName = OperatingSystem.IsWindows() ? baseName + ".exe" : baseName;
        var baseDir = AppContext.BaseDirectory;

        // Ubicaciones candidatas, en orden de preferencia.
        // Cada addon vive en su propia carpeta: Addons/{baseName}/
        // (empaquetado por los targets BuildXxxAddon / CopyXxxAddon del .csproj de RadioMaker).
        string[] candidates = new[]
        {
            Path.Combine(baseDir, "Addons", baseName, exeName),
            Path.Combine(baseDir, "Complementos", exeName),
            Path.Combine(baseDir, "complementos", exeName),
            Path.Combine(baseDir, "Extensions", exeName),
            Path.Combine(baseDir, "extensions", exeName),
            Path.Combine(baseDir, exeName),
        };

        foreach (var path in candidates)
        {
            if (!File.Exists(path)) continue;

            try
            {
                // ===== CROSS-PLATFORM =====
                var psi = new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(path) ?? baseDir
                };
                psi.ArgumentList.Add("--from-radiomaker");
                foreach (var argument in arguments) psi.ArgumentList.Add(argument);

                var process = Process.Start(psi);

                vm.SetLocalizedStatus("Loc.Main.Status.AddonStarting", displayName);

                // ===== LOGGING =====
                try
                {
                    RadioMaker.Core.Logging.AppLogger.Info(
                        "ADDON-LAUNCHER",
                        $"{displayName} iniciado desde {path}");
                }
                catch { }

                return process;
            }
            catch (Exception ex)
            {
                // ===== LOGGING =====
                try
                {
                    RadioMaker.Core.Logging.AppLogger.Error(
                        "ADDON-LAUNCHER",
                        $"Error al iniciar {displayName} desde {path}: {ex.Message}",
                        ex);
                }
                catch { }

                vm.SetLocalizedStatus("Loc.Main.Status.AddonStartError", displayName, ex.Message);
                return null;
            }
        }

        vm.SetLocalizedStatus("Loc.Main.Status.AddonNotFound", displayName, exeName);
        return null;
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1: Menu - Ayuda
    // ═════════════════════════════════════════════════════════════════════

    private void OnMenuAbout(object? sender, RoutedEventArgs e)
    {
        ShowAboutDialog();
    }

    // ═════════════════════════════════════════════════════════════════════
    // MODULO 1 (Edicion) + MODULO 2: Configuracion unificada
    //
    // Desde aca se accede al panel de configuracion que reune TODAS las
    // secciones (Fade, Silencios, Normalizacion, Ducking, Buses, Ruteo,
    // VU Meter, Plugins de formato, Apariencia).
    // ═════════════════════════════════════════════════════════════════════

    private async void OnVst3LiveEffectClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Vst3LiveEffect effect } ||
            DataContext is not MainWindowViewModel vm) return;
        Vst3LiveMenuButton.Flyout?.Hide();
        await vm.Vst3Air.OpenLiveEditorAsync(effect);
    }

    private async void OnConfigureAudioClick(object? sender, RoutedEventArgs e)
    {
        await OpenUnifiedSettingsAsync("fade");
    }

    // SE REMUEVE POR MODIFICACIONES EN LA BARRA DE HERRAMIENTAS
    //private void OnReloadBusesClick(object? sender, RoutedEventArgs e)
    //{
    //    if (DataContext is MainWindowViewModel vm)
    //        vm.ReloadBuses();
    //}

    // ═════════════════════════════════════════════════════════════════════
    // Helpers: apertura de archivo de audio
    // ═════════════════════════════════════════════════════════════════════

    /// -------------
    /// Abre el dialogo nativo y carga el archivo elegido en el bus activo.
    /// Reemplaza al antiguo OnBrowseClick del AXAML previo.
    /// -------------
    private async Task OpenAudioFileAsync()
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var filters = new List<FilePickerFileType>();

        foreach (var (name, exts) in vm.GetFormatGroups())
        {
            var patterns = exts.Select(x => "*" + x).ToArray();
            string label = $"{name} ({string.Join("; ", patterns)})";
            filters.Add(new FilePickerFileType(label) { Patterns = patterns });
        }

        filters.Add(FilePickerFileTypes.All);

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = LocalizationService.GetString("Loc.Dialog.SelectAudio.Title"),
            AllowMultiple = false,
            FileTypeFilter = filters
        });

        if (files.Count == 0) return;

        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        vm.LoadFile(path);
    }

    // ═════════════════════════════════════════════════════════════════════
    // Helpers: guardado de la pestaña activa
    // ═════════════════════════════════════════════════════════════════════

    private async Task SaveActiveTabInternalAsync(bool forceDialog)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var tab = vm.TabHost.SelectedTab;
        if (tab is null)
        {
            vm.SetLocalizedStatus("Loc.Main.Status.NoActiveTabToSave");
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        switch (tab.Content)
        {
            case ScheduledListViewModel sl:
                await SaveScheduledListAsync(sl, topLevel, vm, forceDialog);
                break;

            case TandaEditorViewModel tn:
                await SaveTandaAsync(tn, topLevel, vm, forceDialog);
                break;

            case PlaylistEditorViewModel pl:
                await SavePlaylistAsync(pl, topLevel, vm, forceDialog);
                break;

            case NotesEditorViewModel notes:
                await SaveNotesAsync(notes, topLevel, vm, forceDialog);
                break;

            default:
                vm.SetLocalizedStatus("Loc.Main.Status.TabDoesNotSupportSave", tab.Title);
                break;
        }
    }

    private static async Task SaveScheduledListAsync(
        ScheduledListViewModel sl,
        TopLevel topLevel,
        MainWindowViewModel vm,
        bool forceDialog)
    {
        const string ext = ScheduledListStore.FileExtension; // ".rms"

        if (!forceDialog && !string.IsNullOrEmpty(sl.LoadedFilePath))
        {
            sl.SaveToFile(sl.LoadedFilePath);
            return;
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LocalizationService.GetString("Loc.Dialog.SaveScheduledList.Title"),
            SuggestedFileName = SanitizeFileName(sl.ListName) + ext,
            DefaultExtension = ext.TrimStart('.'),
            FileTypeChoices = new[]
            {
                new FilePickerFileType(LocalizationService.GetString("Loc.Dialog.FileType.ScheduledList"))
                {
                    Patterns = new[] { "*" + ext }
                }
            }
        });

        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        sl.SaveToFile(path);
    }

    private static async Task SaveTandaAsync(
        TandaEditorViewModel tn,
        TopLevel topLevel,
        MainWindowViewModel vm,
        bool forceDialog)
    {
        const string ext = TandaStore.FileExtension; // ".tnd"

        if (!forceDialog && !string.IsNullOrEmpty(tn.LoadedFilePath))
        {
            tn.SaveToFile(tn.LoadedFilePath);
            return;
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LocalizationService.GetString("Loc.Dialog.SaveSequence.Title"),
            SuggestedFileName = SanitizeFileName(tn.TandaName) + ext,
            DefaultExtension = ext.TrimStart('.'),
            FileTypeChoices = new[]
            {
                new FilePickerFileType(LocalizationService.GetString("Loc.Dialog.FileType.Sequence"))
                {
                    Patterns = new[] { "*" + ext }
                }
            }
        });

        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        tn.SaveToFile(path);
    }

    private static async Task SavePlaylistAsync(
        PlaylistEditorViewModel pl,
        TopLevel topLevel,
        MainWindowViewModel vm,
        bool forceDialog)
    {
        const string ext = PlaylistStore.FileExtension; // ".rmf"

        if (!forceDialog && !string.IsNullOrEmpty(pl.LoadedFilePath))
        {
            pl.SaveToFile(pl.LoadedFilePath);
            return;
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LocalizationService.GetString("Loc.Dialog.SavePlaylist.Title"),
            SuggestedFileName = SanitizeFileName(pl.PlaylistName) + ext,
            DefaultExtension = ext.TrimStart('.'),
            FileTypeChoices = new[]
            {
                new FilePickerFileType(LocalizationService.GetString("Loc.Dialog.FileType.Playlist"))
                {
                    Patterns = new[] { "*" + ext }
                }
            }
        });

        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        pl.SaveToFile(path);
    }

    // ═════════════════════════════════════════════════════════════════════
    // Helpers: seleccion de pestaña del modulo 3
    // ═════════════════════════════════════════════════════════════════════

    private void SelectCenterTab(int index)
    {
        try
        {
            var tabControl = this.FindControl<TabControl>("CenterTabs");
            if (tabControl is not null)
                tabControl.SelectedIndex = index;
        }
        catch { }
    }

    // ═════════════════════════════════════════════════════════════════════
    // Helpers: About (ventana con tabs, definida en AboutWindow.axaml)
    // ═════════════════════════════════════════════════════════════════════

    private void ShowAboutDialog()
    {
        var aboutVm = new AboutWindowViewModel();
        var window = new AboutWindow { DataContext = aboutVm };

        _ = window.ShowDialog(this);
    }

    // ═════════════════════════════════════════════════════════════════════
    // Util
    // ═════════════════════════════════════════════════════════════════════
    private static async Task SaveNotesAsync(
    NotesEditorViewModel notes,
    TopLevel topLevel,
    MainWindowViewModel vm,
    bool forceDialog)
    {
        // Sin forzar dialogo y con archivo -> guardar directo.
        if (!forceDialog && notes.HasFilePath)
        {
            notes.Save();
            return;
        }

        var suggested = notes.HasFilePath
            ? Path.GetFileName(notes.LoadedFilePath)
            : "nota.txt";

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = LocalizationService.GetString("Loc.Dialog.SaveNote.Title"),
            SuggestedFileName = suggested,
            DefaultExtension = "txt",
            FileTypeChoices = new[]
            {
                new FilePickerFileType(LocalizationService.GetString("Loc.Dialog.PlainTextFileType"))
                {
                    Patterns = new[] { "*.txt" }
                }
            }
        });

        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        notes.SaveTo(path);
    }

    private async void OnOpenSettingsRequested(object? sender, string sectionKey)
    {
        await OpenUnifiedSettingsAsync(sectionKey);
    }

    private async void OnOpenEmergencySettingsRequested(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        // Abrir la ventana de configuración directamente en la sección Emergencia.
        await OpenUnifiedSettingsAsync("emergency");

        // Al cerrar, el VM valida la config y arma si está OK.
        vm.OnEmergencySettingsClosed();
    }

    private async void OnConfirmStopEmergencyRequested(object? sender, Action<bool> callback)
    {
        var result = await ShowConfirmationDialogAsync(
            LocalizationService.GetString("Loc.Main.Confirm.StopEmergency.Title"),
            string.Format(LocalizationService.GetString("Loc.Main.Confirm.StopEmergency.Message"), Environment.NewLine));

        callback(result);
    }

    private async Task<bool> ShowConfirmationDialogAsync(string title, string message)
    {
        var result = false;

        var dialog = new Window
        {
            Title = title,
            Width = 480,
            Height = 220,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var panel = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 16
        };

        panel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        });

        var buttons = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            Margin = new Avalonia.Thickness(0, 8, 0, 0)
        };

        var cancelBtn = new Button { Content = LocalizationService.GetString("Loc.Main.Confirm.Cancel"), MinWidth = 100 };
        cancelBtn.Click += (_, _) => { result = false; dialog.Close(); };

        var confirmBtn = new Button
        {
            Content = LocalizationService.GetString("Loc.Main.Confirm.Stop"),
            MinWidth = 100,
            Background = Avalonia.Media.Brushes.DarkRed,
            Foreground = Avalonia.Media.Brushes.White
        };
        confirmBtn.Click += (_, _) => { result = true; dialog.Close(); };

        buttons.Children.Add(cancelBtn);
        buttons.Children.Add(confirmBtn);
        panel.Children.Add(buttons);

        dialog.Content = panel;

        await dialog.ShowDialog(this);
        return result;
    }

    /// -------------
    /// Alterna entre maximizado y restaurado.
    /// -------------
    private void ToggleMaximize()
    {
        if (WindowState == WindowState.Maximized)
            WindowState = WindowState.Normal;
        else
            WindowState = WindowState.Maximized;
    }

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "sin_nombre";

        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var clean = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return clean.Trim();
    }

    /// -------------
    /// Abre la ventana unificada de configuracion, opcionalmente posicionada
    /// en una seccion concreta (por ejemplo "buses", "vumeter" o "plugins").
    ///
    /// Al cerrar, recarga la lista de buses del MainWindowViewModel por si
    /// el usuario agrego/elimino/edito algun bus desde la seccion "Buses".
    /// -------------
    private async Task OpenUnifiedSettingsAsync(string initialSectionKey)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        // Propiedad publica: reemplaza al reflection sobre _engine.
        var engine = vm.AudioEngine;

        // Construir todos los sub-VMs que componen la ventana unificada.
        var busesVm = new AudioBusesWindowViewModel(engine);
        var vuMeterVm = new VuMeterSettingsWindowViewModel(vm.VuSettings);
        var pluginsVm = new PluginsWindowViewModel(engine, vm.Vst3Air);

        var settingsVm = new AudioSettingsWindowViewModel(
            vm.Fade,
            vm.Silence,
            vm.Normalization,
            vm.Ducking,
            busesVm,
            vuMeterVm,
            pluginsVm,
            vm.LocutionPanel,
            vm.Behavior,
            vm.Emergency,
            vm);

        // Posicionar en la seccion pedida ANTES de mostrar la ventana.
        if (!string.IsNullOrEmpty(initialSectionKey))
            settingsVm.SelectSection(initialSectionKey);

        var window = new AudioSettingsWindow { DataContext = settingsVm };
        await window.ShowDialog(this);

        // Persistir la configuracion del VU meter al cerrar (por si el
        // usuario cambio algo y no paso por el boton "Cerrar" original).
        try { RadioMaker.UI.Configuration.VuMeterSettingsStore.Save(vm.VuSettings); } catch { }

        // Refrescar la lista de buses del toolbar por si cambio algo.
        vm.ReloadBuses();
    }
}
