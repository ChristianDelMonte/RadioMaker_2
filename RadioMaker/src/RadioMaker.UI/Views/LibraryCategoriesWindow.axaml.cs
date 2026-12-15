using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using RadioMaker.Core.Library;
using RadioMaker.UI.Controls;
using RadioMaker.UI.Localization;
using RadioMaker.UI.ViewModels;

namespace RadioMaker.UI.Views;

public partial class LibraryCategoriesWindow : CustomChromeWindow
{
    private readonly AudioLibraryViewModel _vm = null!;
    private readonly long _catalog;
    private readonly AudioFileViewModel[] _tracks = [];
    private List<LibraryCategory> _categories = [];
    private readonly Dictionary<long, (CheckBox Box, bool? Initial)> _checks = [];
    private static string T(string key) => LocalizationService.GetString("Loc.Library." + key);
    private long CurrentId => (Entries.SelectedItem as LibraryCategory)?.Id ?? 0;

    public LibraryCategoriesWindow() => InitializeComponent();

    public LibraryCategoriesWindow(AudioLibraryViewModel vm, AudioFileViewModel[] tracks) : this()
    {
        _vm = vm;
        _catalog = vm.CatalogId;
        _categories = vm.Categories;
        _tracks = tracks;
        if (tracks.Length > 0 && _categories.Count > 0)
        {
            ShowAssignments();
            return;
        }

        foreach (string color in new[] { "#3182F6", "#06B6D4", "#10B981", "#84CC16", "#FACC15",
                     "#F97316", "#EF4444", "#EC4899", "#A855F7", "#64748B" })
        {
            var button = new Button
            {
                Width = 25, Height = 26, Padding = new Thickness(3),
                Content = Swatch(color)
            };
            ToolTip.SetTip(button, color);
            button.Click += (_, _) => Hex.Text = color;
            Palette.Children.Add(button);
        }
        Entries.ItemsSource = _categories;
        Edit(null);
    }

    private static Border Swatch(string color) => new()
    {
        Background = Brush.Parse(color), Width = 15, Height = 15, CornerRadius = new CornerRadius(3)
    };

    private void ShowAssignments()
    {
        Title = T("Assign");
        Manager.IsVisible = false;
        Assignment.IsVisible = true;
        Hint.Text = string.Format(T("Selection"), _tracks.Length) + (_tracks.Length > 1 ? " " + T("Mixed") : "");
        foreach (var category in _categories)
        {
            int count = _tracks.Count(t => t.Categories.Any(c => c.Id == category.Id));
            bool? initial = count == 0 ? false : count == _tracks.Length ? true : null;
            var box = new CheckBox
            {
                IsChecked = initial,
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 9,
                    Children = { Swatch(category.Color), new TextBlock { Text = category.Label } }
                }
            };
            Choices.Children.Add(box);
            _checks.Add(category.Id, (box, initial));
        }
    }

    private void SelectEntry(object? sender, SelectionChangedEventArgs e) => Edit(Entries.SelectedItem as LibraryCategory);

    private void NewEntry(object? sender, RoutedEventArgs e)
    {
        Entries.SelectedItem = null;
        Edit(null);
        EntryName.Focus();
    }

    private void Edit(LibraryCategory? entry)
    {
        Message.IsVisible = false;
        Remove.IsEnabled = entry != null;
        EntryName.Text = entry?.Name ?? "";
        Hex.Text = entry?.Color ?? "#3182F6";
        List<LibraryCategory> roots = [new(0, null, T("Root"), "#808080")];
        roots.AddRange(_categories.Where(c => c.ParentId == null && c.Id != entry?.Id));
        ParentChoice.ItemsSource = roots;
        ParentChoice.SelectedItem = roots.FirstOrDefault(c => c.Id == entry?.ParentId) ?? roots[0];
        ParentChoice.IsEnabled = entry == null || !_categories.Any(c => c.ParentId == entry.Id);
    }

    private void PreviewColor(object? sender, TextChangedEventArgs e) =>
        Sample.Background = Color.TryParse(Hex.Text ?? "", out var color) ? new SolidColorBrush(color) : null;

    private void ShowMessage(string key)
    {
        Message.Text = T(key);
        Message.IsVisible = true;
    }

    private void AskDelete(object? sender, RoutedEventArgs e)
    {
        if (_categories.Any(c => c.ParentId == CurrentId)) { ShowMessage("HasChildren"); return; }
        Confirmation(true);
        ShowMessage("ConfirmDelete");
    }

    private void Confirmation(bool active)
    {
        Manager.IsEnabled = Commit.IsVisible = Dismiss.IsVisible = !active;
        Confirm.IsVisible = Back.IsVisible = active;
        Message.IsVisible = false;
    }

    private void CancelDelete(object? sender, RoutedEventArgs e) => Confirmation(false);
    private void DismissDialog(object? sender, RoutedEventArgs e) => Close();

    private async void Delete(object? sender, RoutedEventArgs e)
    {
        long id = CurrentId;
        Confirmation(false);
        await UpdateAsync(() => { _vm.Store.DeleteCategory(_catalog, id); return 0; });
    }

    private async void Save(object? sender, RoutedEventArgs e)
    {
        if (Assignment.IsVisible)
        {
            var changes = _checks.Where(p => p.Value.Box.IsChecked is bool b && b != p.Value.Initial)
                .ToDictionary(p => p.Key, p => p.Value.Box.IsChecked == true);
            if (changes.Count == 0) { Close(); return; }
            var paths = _tracks.Select(t => t.FullPath).ToArray();
            await UpdateAsync(() => { _vm.Store.AssignCategories(_catalog, paths, changes); return 0; });
            return;
        }

        long id = CurrentId;
        long? parent = ParentChoice.SelectedItem is LibraryCategory { Id: > 0 } root ? root.Id : null;
        string name = EntryName.Text?.Trim() ?? "";
        string color = Hex.Text?.Trim() ?? "";
        if (name.Length == 0 || color.Length != 7 || !color.StartsWith('#') || !color.Skip(1).All(Uri.IsHexDigit))
        { ShowMessage("InvalidCategory"); return; }
        if (_categories.Any(c => c.Id != id && c.ParentId == parent &&
            string.Equals(c.Name.Normalize(), name.Normalize(), StringComparison.OrdinalIgnoreCase)))
        { ShowMessage("DuplicateCategory"); return; }
        await UpdateAsync(() => _vm.Store.SaveCategory(_catalog, id, parent, name, color));
    }

    private async Task UpdateAsync(Func<long> write)
    {
        Body.IsEnabled = false;
        try
        {
            long id = await Task.Run(write);
            _vm.Store.NotifyChanged(_catalog);
            if (Assignment.IsVisible) { Close(); return; }
            _categories = await Task.Run(() => _vm.Store.GetCategories(_catalog));
            Entries.ItemsSource = _categories;
            Entries.SelectedItem = _categories.FirstOrDefault(c => c.Id == id);
            if (_tracks.Length > 0) ShowAssignments();
        }
        catch (Exception ex) { _vm.Fail(ex); ShowMessage("Error"); }
        finally { Body.IsEnabled = true; }
    }
}
