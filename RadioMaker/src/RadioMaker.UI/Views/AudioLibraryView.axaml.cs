using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using RadioMaker.UI.Localization;
using RadioMaker.UI.Services;
using RadioMaker.UI.ViewModels;

namespace RadioMaker.UI.Views;

public partial class AudioLibraryView : UserControl
{
    private (Point Start, PointerPressedEventArgs Press, AudioFileViewModel Row)? _pressed;

    public AudioLibraryView()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
        Rows.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(Rows).Properties.IsRightButtonPressed &&
                (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>() is { IsSelected: false } item)
                Rows.SelectedItem = item.DataContext;
            _pressed = e.GetCurrentPoint(Rows).Properties.IsLeftButtonPressed &&
                (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>()?.DataContext is AudioFileViewModel row
                ? (e.GetPosition(Rows), e, row) : null;
        }, RoutingStrategies.Tunnel);
        Rows.AddHandler(PointerMovedEvent, StartDrag, RoutingStrategies.Tunnel);
        Rows.AddHandler(PointerReleasedEvent, (_, _) => _pressed = null, RoutingStrategies.Tunnel);
    }

    private async void Manage(object? sender, RoutedEventArgs e) => await CategoriesAsync(false);
    private async void Assign(object? sender, RoutedEventArgs e) => await CategoriesAsync(true);

    private async Task CategoriesAsync(bool assign)
    {
        if (DataContext is not AudioLibraryViewModel vm || TopLevel.GetTopLevel(this) is not Window owner) return;
        var tracks = Rows.SelectedItems?.OfType<AudioFileViewModel>().ToArray() ?? [];
        if (assign && tracks.Length == 0) return;
        try
        {
            var dialog = new LibraryCategoriesWindow(vm, assign ? tracks : []);
            await dialog.ShowDialog(owner);
        }
        catch (Exception ex) { vm.Fail(ex); }
    }

    private async void StartDrag(object? sender, PointerEventArgs e)
    {
        if (_pressed is not { } drag || !e.GetCurrentPoint(Rows).Properties.IsLeftButtonPressed) return;
        var delta = e.GetPosition(Rows) - drag.Start;
        if (Math.Abs(delta.X) + Math.Abs(delta.Y) < 6) return;
        _pressed = null;
        var data = new DataTransfer();
        data.Add(DataTransferItem.CreateText(drag.Row.FullPath));
        try { await DragDrop.DoDragDropAsync(drag.Press, data, DragDropEffects.Copy); }
        catch (OperationCanceledException) { }
        catch (Exception ex) { (DataContext as AudioLibraryViewModel)?.Fail(ex); }
    }

    private void Preview(object? sender, TappedEventArgs e)
    {
        if (DataContext is AudioLibraryViewModel vm && sender is Control { DataContext: AudioFileViewModel row })
        {
            vm.SelectedTrack = row;
            vm.PreviewCommand.Execute(null);
        }
    }

    private async void PickFolders(object? sender, RoutedEventArgs e) => await PickAsync(true);
    private async void PickFiles(object? sender, RoutedEventArgs e) => await PickAsync(false);

    private async Task PickAsync(bool folders)
    {
        if (DataContext is not AudioLibraryViewModel vm || TopLevel.GetTopLevel(this) is not { } top) return;
        try
        {
            IEnumerable<IStorageItem> selected = folders
                ? await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                    { AllowMultiple = true, Title = LocalizationService.GetString("Loc.Library.Folder") })
                : await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                    { AllowMultiple = true, Title = LocalizationService.GetString("Loc.Library.Files"),
                      FileTypeFilter = [AudioFilePickerHelper.CreateAudioFileType(AudioFilePickerHelper.GetSupportedExtensions(this))] });
            var paths = selected.Select(item => item.TryGetLocalPath()).OfType<string>().ToArray();
            if (paths.Length > 0) await vm.ImportAsync(paths);
        }
        catch (Exception ex) { vm.Fail(ex); }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = DataContext is AudioLibraryViewModel { Busy: false } &&
            (e.DataTransfer.Contains(DataFormat.File) || e.DataTransfer.Contains(DataFormat.Text))
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        if (DataContext is not AudioLibraryViewModel { Busy: false } vm) return;
        try
        {
            var paths = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
            if (paths is not { Length: > 0 } && e.DataTransfer.TryGetText() is { } path &&
                System.IO.Path.IsPathFullyQualified(path)) paths = [path];
            if (paths is { Length: > 0 }) await vm.ImportAsync(paths);
        }
        catch (Exception ex) { vm.Fail(ex); }
    }
}
