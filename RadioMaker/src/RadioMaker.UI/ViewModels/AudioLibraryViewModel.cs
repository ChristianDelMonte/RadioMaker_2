using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RadioMaker.Core.Library;
using RadioMaker.Core.Logging;
using RadioMaker.UI.Localization;

namespace RadioMaker.UI.ViewModels;

public sealed partial class AudioLibraryViewModel : ViewModelBase, IDisposable
{
    private readonly AudioLibrary _store;
    private bool _disposed;
    private CancellationTokenSource? _query, _scan;
    private int _page;
    private bool _loading;
    private long _catalogId;
    private int _catalogRequest;
    public long CatalogId => _catalogId;
    internal AudioLibrary Store => _store;
    public List<LibraryCategory> Categories { get; private set; } = [];
    [ObservableProperty] private List<LibraryCategory> _filters = [];
    [ObservableProperty] private LibraryCategory? _filter;
    private bool _updatingFilters;

    partial void OnFilterChanged(LibraryCategory? value)
    {
        if (_updatingFilters || value == null) return;
        _page = 0;
        _ = SearchAsync();
    }

    private void RefreshFilters(List<LibraryCategory> categories, long selected)
    {
        Categories = categories;
        List<LibraryCategory> filters = [
            new(AudioLibrary.AllTracks, null, T("All"), "#8794A8"),
            new(AudioLibrary.Uncategorized, null, T("Uncategorized"), "#8794A8"),
            .. categories
        ];
        if (Filters.SequenceEqual(filters) && Filter?.Id == selected) return;
        _updatingFilters = true;
        try
        {
            Filters = filters;
            Filter = filters.FirstOrDefault(c => c.Id == selected) ?? filters[0];
        }
        finally { _updatingFilters = false; }
    }
    public FileSystemBrowserViewModel Browser { get; }

    [ObservableProperty] private List<Catalog> _catalogs = [];
    [ObservableProperty] private Catalog? _selectedCatalog;
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _newName = "";
    [ObservableProperty] private bool _creating;
    [ObservableProperty] private bool _busy;
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private string _range = "";
    [ObservableProperty] private bool _previousEnabled;
    [ObservableProperty] private bool _nextEnabled;
    [ObservableProperty] private List<AudioFileViewModel> _tracks = [];
    [ObservableProperty] private AudioFileViewModel? _selectedTrack;

    private static string T(string key) => LocalizationService.GetString("Loc.Library." + key);

    public AudioLibraryViewModel(AudioLibrary store, FileSystemBrowserViewModel browser, long catalogId = 1)
    {
        _store = store;
        Browser = browser;
        _catalogId = Math.Max(1, catalogId);
        store.Changed += OnChanged;
        LocalizationService.LanguageChanged += OnLanguage;
        _ = LoadCatalogsAsync();
    }

    internal void RestoreCatalog(long id)
    {
        if (id <= 1) return;
        _catalogId = id;
        _ = LoadCatalogsAsync();
    }

    private void OnLanguage(object? sender, EventArgs e)
    {
        if (!Busy) Status = "";
        _ = LoadCatalogsAsync();
    }

    private void OnChanged(long id)
    {
        if (id == 0) _ = LoadCatalogsAsync();
        else if (id == CatalogId) _ = SearchAsync();
    }

    private async Task LoadCatalogsAsync()
    {
        int request = ++_catalogRequest;
        try
        {
            var items = await Task.Run(_store.Catalogs);
            if (_disposed || request != _catalogRequest) return;
            items[0] = new(1, T("Default"));
            var current = items.FirstOrDefault(x => x.Id == CatalogId) ?? items[0];
            _loading = true;
            Catalogs = items;
            SelectedCatalog = current;
            _catalogId = current.Id;
            _loading = false;
            await SearchAsync();
        }
        catch (Exception e) { Fail(e); }
    }

    partial void OnSelectedCatalogChanged(Catalog? value)
    {
        if (_loading || value == null || value.Id == _catalogId) return;
        _catalogId = value.Id;
        RefreshFilters([], AudioLibrary.AllTracks);
        Status = "";
        Tracks = [];
        SelectedTrack = null;
        _page = 0;
        _ = SearchAsync();
    }

    partial void OnSearchChanged(string value)
    {
        _page = 0;
        _ = SearchAsync(true);
    }

    private async Task SearchAsync(bool delay = false)
    {
        _query?.Cancel();
        using var request = new CancellationTokenSource();
        _query = request;
        try
        {
            if (delay) await Task.Delay(220, request.Token);
            var (id, filter, page) = (CatalogId, Search, _page);
            long category = Filter?.Id ?? AudioLibrary.AllTracks;
            var results = await Task.Run(() => _store.Search(id, filter, page, request.Token, category), request.Token);
            if (request.IsCancellationRequested) return;
            RefreshFilters(results.Categories, category);
            if (results.Total <= page * AudioLibrary.PageSize && page > 0)
            {
                _page = 0;
                _ = SearchAsync();
                return;
            }
            Tracks = results.Tracks.ConvertAll(row => new AudioFileViewModel(row));
            int total = results.Total;
            int first = page * AudioLibrary.PageSize;
            Range = total == 0 ? T("Empty") : $"{first+1}–{first+Tracks.Count} / {total}";
            PreviousEnabled = page > 0;
            NextEnabled = first + Tracks.Count < total;
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception e) { Fail(e); }
        finally { if (_query == request) _query = null; }
    }

    [RelayCommand] private void Previous() { if (PreviousEnabled) { _page--; _ = SearchAsync(); } }
    [RelayCommand] private void Next() { if (NextEnabled) { _page++; _ = SearchAsync(); } }
    [RelayCommand] private void ToggleCreate() => Creating = !Creating;

    [RelayCommand]
    private async Task CreateAsync()
    {
        var name = NewName.Trim();
        if (Busy || name.Length == 0) return;
        Busy = true;
        try
        {
            if (Catalogs.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                Status = T("Duplicate");
                return;
            }
            long id = await Task.Run(() => _store.Create(name));
            if (!_disposed)
            {
                _catalogId = id;
                RefreshFilters([], AudioLibrary.AllTracks);
                NewName = Status = Search = "";
                Tracks = [];
                _page = 0;
                Creating = false;
            }
            _store.NotifyChanged(0);
        }
        catch (Exception e) { Fail(e); }
        finally { Busy = false; }
    }

    [RelayCommand] private Task RefreshAsync() => ImportAsync([]);
    [RelayCommand] private void Cancel() => _scan?.Cancel();

    public async Task ImportAsync(string[] paths)
    {
        if (Busy || _disposed) return;
        long id = CatalogId;
        Busy = true;
        using var scan = new CancellationTokenSource();
        _scan = scan;
        Status = T("Scanning");
        string Message(ScanProgress p) => string.Format(T("Progress"), p.Examined, p.Updated, p.Failed);
        var progress = new Progress<ScanProgress>(p => { if (_scan == scan) Status = Message(p); });
        try
        {
            var result = await Task.Run(() => _store.Scan(id, paths, progress, scan.Token), scan.Token);
            Status = Message(result);
        }
        catch (OperationCanceledException) when (scan.IsCancellationRequested) { Status = T("Cancelled"); }
        catch (Exception e) { Fail(e); }
        finally
        {
            _scan = null;
            Busy = false;
            _store.NotifyChanged(id);
        }
    }

    [RelayCommand]
    private void Preview()
    {
        if (SelectedTrack is not { } track) return;
        if (!System.IO.File.Exists(track.FullPath)) { Status = T("Unavailable"); return; }
        Status = "";
        Browser.PlayFile(track.FullPath);
        if (!Browser.IsPlaying) Status = T("Unavailable");
    }

    internal void Fail(Exception e)
    {
        AppLogger.Error("LIBRARY", e.Message, e);
        Status = T("Error");
    }

    public void Dispose()
    {
        _store.Changed -= OnChanged;
        LocalizationService.LanguageChanged -= OnLanguage;
        _disposed = true;
        _query?.Cancel();
        _scan?.Cancel();
    }
}
