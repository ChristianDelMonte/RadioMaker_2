using Microsoft.Data.Sqlite;

namespace RadioMaker.Core.Library;

public sealed record LibraryCategory(long Id, long? ParentId, string Name, string Color, string ParentName = "")
{
    public string Label => ParentId is null ? Name : $"{ParentName} › {Name}";
}

public sealed partial class AudioLibrary
{
    public const long AllTracks = 0, Uncategorized = -1;

    private static List<LibraryCategory> ReadCategories(SqliteConnection db, SqliteTransaction tx, long catalog)
    {
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT c.id,c.parent,c.name,c.color,coalesce(p.name,'')
            FROM categories c LEFT JOIN categories p ON p.id=c.parent
            WHERE c.catalog=$catalog
            ORDER BY coalesce(p.name_key,c.name_key), c.parent IS NOT NULL, c.name_key
            """;
        cmd.Parameters.AddWithValue("$catalog", catalog);
        using var reader = cmd.ExecuteReader();
        List<LibraryCategory> result = [];
        while (reader.Read())
            result.Add(new(reader.GetInt64(0), reader.IsDBNull(1) ? null : reader.GetInt64(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4)));
        return result;
    }

    public List<LibraryCategory> GetCategories(long catalog)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true);
        return ReadCategories(db, tx, catalog);
    }

    public long SaveCategory(long catalog, long id, long? parent, string name, string color)
    {
        name = name.Trim();
        if (name.Length is 0 or > 64 || color.Length != 7 || color[0] != '#' ||
            !color.Skip(1).All(Uri.IsHexDigit)) throw new ArgumentException("Invalid category");

        using var db = Open();
        using var tx = db.BeginTransaction();
        var categories = ReadCategories(db, tx, catalog);
        if (id != 0 && !categories.Any(c => c.Id == id)) throw new InvalidOperationException();
        if (parent.HasValue && (parent == id || categories.Any(c => c.ParentId == id) ||
            !categories.Any(c => c.Id == parent && c.ParentId == null)))
            throw new ArgumentException("Invalid parent");

        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = id == 0
            ? "INSERT INTO categories(catalog,parent,name,name_key,color) VALUES($catalog,$parent,$name,$key,$color) RETURNING id"
            : "UPDATE categories SET parent=$parent,name=$name,name_key=$key,color=$color WHERE catalog=$catalog AND id=$id RETURNING id";
        if (id != 0) cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$catalog", catalog);
        cmd.Parameters.AddWithValue("$parent", (object?)parent ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$key", name.Normalize().ToUpperInvariant());
        cmd.Parameters.AddWithValue("$color", color.ToUpperInvariant());
        long saved = (long)cmd.ExecuteScalar()!;
        tx.Commit();
        return saved;
    }

    public void DeleteCategory(long catalog, long id)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        // Parent references are restricted. Only links to tracks cascade.
        cmd.CommandText = "DELETE FROM categories WHERE catalog=$catalog AND id=$id";
        cmd.Parameters.AddWithValue("$catalog", catalog);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void AssignCategories(long catalog, string[] paths, IReadOnlyDictionary<long, bool> changes)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.Parameters.AddWithValue("$catalog", catalog);
        var key = cmd.Parameters.Add("$key", SqliteType.Text);
        var category = cmd.Parameters.Add("$category", SqliteType.Integer);
        foreach (var (id, add) in changes)
        {
            category.Value = id;
            cmd.CommandText = add
                ? "INSERT OR IGNORE INTO track_categories(catalog,track_key,category) VALUES($catalog,$key,$category)"
                : "DELETE FROM track_categories WHERE catalog=$catalog AND track_key=$key AND category=$category";
            foreach (var path in paths)
            {
                key.Value = TrackKey(path);
                cmd.ExecuteNonQuery();
            }
        }
        tx.Commit();
    }

    private static string TrackKey(string path) => OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path;
}
