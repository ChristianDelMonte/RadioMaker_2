using System.Text.Json;
using RMCast.Core;

namespace RMCast.UI;

internal sealed record CastPreferences(string? Language, string? Theme, CastSettings Settings, string? InputName)
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RMCast", "settings.json");

    public static CastPreferences Load()
    {
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<CastPreferences>(File.ReadAllText(FilePath)) is
                { Settings: { Host: not null, Mount: not null, StreamId: not null, User: not null, Name: not null } } saved)
                return saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new(null, null, CastSettings.Default, null);
    }

    public bool Save()
    {
        string temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temporary); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
