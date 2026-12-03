using System.Text.Json;
using RadioMaker.Core.Engine;

namespace RadioMaker.UI.Configuration;

internal sealed record Vst3AirSettings(string[] Chain, bool Bypass, Vst3EffectState?[]? States = null);

internal sealed class Vst3AirSettingsStore(string dataDirectory)
{
    internal Vst3AirSettingsStore() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadioMaker")) { }

    internal string PluginDirectory { get; } = Path.Combine(dataDirectory, "Plugins", "VST3");
    private string SettingsPath { get; } = Path.Combine(dataDirectory, "vst3-air.json");

    internal Vst3AirSettings Load()
    {
        if (!File.Exists(SettingsPath)) return new Vst3AirSettings([], false);
        return JsonSerializer.Deserialize<Vst3AirSettings>(File.ReadAllText(SettingsPath)) ??
            new Vst3AirSettings([], false);
    }

    internal void Save(Vst3AirSettings settings)
    {
        Directory.CreateDirectory(dataDirectory);
        var temporary = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings));
            File.Move(temporary, SettingsPath, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
