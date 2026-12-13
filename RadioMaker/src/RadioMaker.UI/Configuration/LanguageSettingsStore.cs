using System.Text.Json;
using RadioMaker.Localization;

namespace RadioMaker.UI.Configuration;

/// <summary>Persists the operator's interface language choice.</summary>
public static class LanguageSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string ConfigPath { get; } = BuildPath();

    public static string LoadOrCreate()
    {
        if (TryLoad(out var language)) return language;

        var detectedLanguage = DetectSystemLanguage();
        Save(detectedLanguage);
        return detectedLanguage;
    }

    public static bool TryLoad(out string language)
    {
        language = "";
        try
        {
            if (!File.Exists(ConfigPath)) return false;
            var settings = JsonSerializer.Deserialize<LanguageSettings>(File.ReadAllText(ConfigPath), JsonOptions);
            if (UiLanguages.Normalize(settings?.Language) is not { } configured) return false;
            language = configured;
            return true;
        }
        catch
        {
            // A missing or unreadable preference is treated as a first launch.
            return false;
        }
    }

    public static string DetectSystemLanguage() => UiLanguages.DetectSystemLanguage();

    public static void Save(string language)
    {
        if (UiLanguages.Normalize(language) is not { } supported) return;
        try
        {
            var directory = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(new LanguageSettings { Language = supported }, JsonOptions));
        }
        catch { }
    }

    private static string BuildPath()
    {
        var root = Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.Create);
        return Path.Combine(root, "RadioMaker", "language.json");
    }

    private sealed class LanguageSettings
    {
        public int Version { get; set; } = 1;
        public string Language { get; set; } = "";
    }
}
