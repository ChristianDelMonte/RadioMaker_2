using Microsoft.Data.Sqlite;
using RadioMaker.Core.Scheduling;
using RadioMaker.Core.Tags;

namespace RadioMaker.Core.Library;

public sealed record Catalog(long Id, string Name);
public sealed record LibraryTrack(string Path, string Title, string Artist, string Album, string Genre, double Seconds)
{
    public LibraryCategory[] Categories { get; init; } = [];
    public string Duration => Seconds <= 0 ? "—" : TimeSpan.FromSeconds(Seconds)
        .ToString(Seconds >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
    public string Details => string.Join(" · ", new[] { Artist, Album, Genre }.Where(x => x.Length > 0));
}
public sealed record LibraryPage(List<LibraryTrack> Tracks, int Total, List<LibraryCategory> Categories);
public record struct ScanProgress(int Examined, int Updated, int Failed);

// One database per user. Every operation uses a separate connection on a worker thread.
public sealed partial class AudioLibrary
{
    public const int PageSize = 200;
    private readonly string _path;
    private readonly HashSet<string> _extensions;
    private readonly object _initLock = new();
    private bool _ready;
    private readonly SemaphoreSlim _scanner = new(1);
    public event Action<long>? Changed;

    public AudioLibrary(IEnumerable<string> extensions, string? directory = null)
    {
        _path = Path.Combine(directory ?? Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData), "RadioMaker", "Database"), "RadioMaker.db");
        _extensions = new(extensions, StringComparer.OrdinalIgnoreCase) { ".rmw" };
        _extensions.ExceptWith([".rmf", ".tnd", ".rcb", ".rms", ".rme"]);
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path, ForeignKeys = true, DefaultTimeout = 5
        }.ToString());
        try
        {
            lock (_initLock)
            {
                if (!_ready) Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                db.Open();
                if (!_ready)
                {
                    using var schema = db.CreateCommand();
                    schema.CommandText = "PRAGMA user_version";
                    if ((long)schema.ExecuteScalar()! > 2) throw new InvalidDataException("Unsupported library version");
                    schema.CommandText = """
                        PRAGMA journal_mode=WAL;
                        BEGIN IMMEDIATE;
                        CREATE TABLE IF NOT EXISTS catalogs(id INTEGER PRIMARY KEY, name TEXT NOT NULL, key TEXT UNIQUE NOT NULL);
                        INSERT OR IGNORE INTO catalogs VALUES (1, '', '');
                        CREATE TABLE IF NOT EXISTS sources(
                            catalog INTEGER REFERENCES catalogs, path TEXT, PRIMARY KEY(catalog,path));
                        CREATE TABLE IF NOT EXISTS tracks(
                            catalog INTEGER REFERENCES catalogs, key TEXT, path TEXT NOT NULL,
                            size INTEGER, modified INTEGER, title TEXT, artist TEXT, album TEXT,
                            genre TEXT, seconds REAL, search TEXT, PRIMARY KEY(catalog,key));
                        CREATE INDEX IF NOT EXISTS by_title ON tracks(catalog,title COLLATE NOCASE,key);
                        CREATE TABLE IF NOT EXISTS categories(
                            id INTEGER PRIMARY KEY AUTOINCREMENT, catalog INTEGER NOT NULL REFERENCES catalogs,
                            parent INTEGER, name TEXT NOT NULL, name_key TEXT NOT NULL, color TEXT NOT NULL,
                            UNIQUE(catalog,id), FOREIGN KEY(catalog,parent) REFERENCES categories(catalog,id) ON DELETE RESTRICT);
                        CREATE UNIQUE INDEX IF NOT EXISTS category_name ON categories(catalog,ifnull(parent,0),name_key);
                        CREATE TABLE IF NOT EXISTS track_categories(
                            catalog INTEGER NOT NULL, track_key TEXT NOT NULL, category INTEGER NOT NULL,
                            PRIMARY KEY(catalog,track_key,category),
                            FOREIGN KEY(catalog,track_key) REFERENCES tracks(catalog,key) ON DELETE CASCADE,
                            FOREIGN KEY(catalog,category) REFERENCES categories(catalog,id) ON DELETE CASCADE);
                        CREATE INDEX IF NOT EXISTS by_category ON track_categories(catalog,category,track_key);
                        PRAGMA user_version=2;
                        COMMIT;
                        """;
                    schema.ExecuteNonQuery();
                    _ready = true;
                }
            }
            return db;
        }
        catch { db.Dispose(); throw; }
    }

    public List<Catalog> Catalogs()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT id,name FROM catalogs ORDER BY id";
        using var reader = cmd.ExecuteReader();
        var result = new List<Catalog>();
        while (reader.Read()) result.Add(new(reader.GetInt64(0), reader.GetString(1)));
        return result;
    }

    public long Create(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            INSERT INTO catalogs(name,key) VALUES($name,$key) ON CONFLICT(key) DO NOTHING;
            SELECT id FROM catalogs WHERE key=$key;
            """;
        cmd.Parameters.AddWithValue("$name", name.Trim());
        cmd.Parameters.AddWithValue("$key", name.Trim().ToUpperInvariant());
        return (long)cmd.ExecuteScalar()!;
    }

    public LibraryPage Search(long id, string query, int page, CancellationToken token, long category = AllTracks)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        var categories = ReadCategories(db, tx, id);
        var byId = categories.ToDictionary(c => c.Id);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        string filter = " FROM tracks WHERE catalog=$id AND ($q='' OR instr(search,$q)>0)";
        if (category == Uncategorized)
            filter += " AND NOT EXISTS(SELECT 1 FROM track_categories WHERE catalog=$id AND track_key=tracks.key)";
        else if (byId.ContainsKey(category))
        {
            filter += """
                 AND key IN (SELECT track_key FROM track_categories WHERE catalog=$id AND category IN
                    (SELECT id FROM categories WHERE catalog=$id AND (id=$category OR parent=$category)))
                """;
            cmd.Parameters.AddWithValue("$category", category);
        }
        cmd.CommandText = "SELECT COUNT(*)" + filter;
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$q", query.Trim().ToUpperInvariant());
        token.ThrowIfCancellationRequested();
        int count = Convert.ToInt32(cmd.ExecuteScalar());
        token.ThrowIfCancellationRequested();
        cmd.CommandText = """
            SELECT path,title,artist,album,genre,seconds,
                (SELECT group_concat(category) FROM track_categories WHERE catalog=$id AND track_key=tracks.key)
            """ + filter +
            " ORDER BY title COLLATE NOCASE,key LIMIT $limit OFFSET $offset";
        cmd.Parameters.AddWithValue("$limit", PageSize);
        cmd.Parameters.AddWithValue("$offset", page * PageSize);
        using var reader = cmd.ExecuteReader();
        var rows = new List<LibraryTrack>();
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            rows.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetDouble(5))
            {
                Categories = reader.IsDBNull(6) ? [] : reader.GetString(6).Split(',')
                    .Select(value => byId[long.Parse(value, System.Globalization.CultureInfo.InvariantCulture)]).ToArray()
            });
        }
        return new(rows, count, categories);
    }

    public void NotifyChanged(long id) => Changed?.Invoke(id);

    public ScanProgress Scan(long id, string[] paths, IProgress<ScanProgress> progress, CancellationToken token)
    {
        _scanner.Wait(token);
        try
        {
            using var db = Open();
            using var cmd = db.CreateCommand();
            cmd.Parameters.AddWithValue("$id", id);
            var roots = new List<string>();
            foreach (var path in paths)
            {
                token.ThrowIfCancellationRequested();
                var fullPath = Path.GetFullPath(path);
                if (!Directory.Exists(fullPath) && !_extensions.Contains(Path.GetExtension(fullPath))) continue;
                roots.Add(fullPath);
                cmd.CommandText = "INSERT OR IGNORE INTO sources VALUES($id,$path)";
                cmd.Parameters.AddWithValue("$path", fullPath);
                cmd.ExecuteNonQuery();
                cmd.Parameters.RemoveAt("$path");
            }
            // Adding one file should not walk previously imported folders.
            if (paths.Length == 0)
            {
                cmd.CommandText = "SELECT path FROM sources WHERE catalog=$id";
                using var reader = cmd.ExecuteReader();
                while (reader.Read()) roots.Add(reader.GetString(0));
            }

            var stats = new ScanProgress();
            var batch = new List<(FileInfo File, string Key, LibraryTrack Track)>();
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System };
            long lastReport = Environment.TickCount64;
            cmd.CommandText = "SELECT 1 FROM tracks WHERE catalog=$id AND key=$key AND size=$size AND modified=$modified";
            var key = cmd.Parameters.Add("$key", SqliteType.Text);
            var size = cmd.Parameters.Add("$size", SqliteType.Integer);
            var modified = cmd.Parameters.Add("$modified", SqliteType.Integer);
            foreach (var root in roots)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    bool folder = Directory.Exists(root);
                    if (!folder && !File.Exists(root)) { stats.Failed++; continue; }
                    IEnumerable<string> files = folder ? Directory.EnumerateFiles(root, "*", options) : [root];
                    foreach (var path in files)
                    {
                        token.ThrowIfCancellationRequested();
                        if (!_extensions.Contains(Path.GetExtension(path))) continue;
                        stats.Examined++;
                        if (Environment.TickCount64 - lastReport >= 150)
                        {
                            progress.Report(stats);
                            lastReport = Environment.TickCount64;
                        }
                        try
                        {
                            var file = new FileInfo(path);
                            string pathKey = TrackKey(path);
                            key.Value = pathKey;
                            size.Value = file.Length;
                            modified.Value = file.LastWriteTimeUtc.Ticks;
                            if (cmd.ExecuteScalar() != null) continue;
                            var tags = file.Extension.Equals(".rmw", StringComparison.OrdinalIgnoreCase)
                                ? AudioTagInfo.Empty : AudioTagReader.Read(path, includeCover: false);
                            double duration = tags.Duration.TotalSeconds;
                            if (duration <= 0) duration = AudioFileInfoReader.GetDurationSeconds(path);
                            string title = string.IsNullOrWhiteSpace(tags.Title) ? Path.GetFileNameWithoutExtension(path) : tags.Title;
                            batch.Add((file, pathKey, new(path,title,tags.Performers,tags.Album,tags.Genres,duration)));
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        { stats.Failed++; }
                        if (batch.Count >= 64) Flush();
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { stats.Failed++; }
            }
            Flush();
            return stats;

            void Flush()
            {
                if (batch.Count == 0) return;
                token.ThrowIfCancellationRequested();
                using var tx = db.BeginTransaction();
                using var write = db.CreateCommand();
                write.Transaction = tx;
                write.CommandText = """
                    INSERT INTO tracks VALUES($id,$key,$path,$size,$modified,$title,$artist,$album,$genre,$seconds,$search)
                    ON CONFLICT(catalog,key) DO UPDATE SET size=excluded.size, modified=excluded.modified,
                    path=excluded.path, title=excluded.title, artist=excluded.artist, album=excluded.album,
                    genre=excluded.genre, seconds=excluded.seconds, search=excluded.search
                    """;
                foreach (var (file, pathKey, row) in batch)
                {
                    write.Parameters.Clear();
                    write.Parameters.AddWithValue("$id",id);
                    write.Parameters.AddWithValue("$key",pathKey);
                    write.Parameters.AddWithValue("$path",row.Path);
                    write.Parameters.AddWithValue("$size",file.Length);
                    write.Parameters.AddWithValue("$modified",file.LastWriteTimeUtc.Ticks);
                    write.Parameters.AddWithValue("$title",row.Title);
                    write.Parameters.AddWithValue("$artist",row.Artist);
                    write.Parameters.AddWithValue("$album",row.Album);
                    write.Parameters.AddWithValue("$genre",row.Genre);
                    write.Parameters.AddWithValue("$seconds",row.Seconds);
                    write.Parameters.AddWithValue("$search",string.Join(' ',row.Title,row.Artist,row.Album,row.Genre,row.Path).ToUpperInvariant());
                    write.ExecuteNonQuery();
                }
                tx.Commit();
                stats.Updated += batch.Count;
                batch.Clear();
            }
        }
        finally { _scanner.Release(); }
    }
}
