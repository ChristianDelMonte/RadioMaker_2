using System.Globalization;

namespace RadioMaker.Localization;

internal static class UiLanguages
{
    public static string? Normalize(string? code) => code?.Split('-', 2)[0].ToLowerInvariant() switch
    {
        "es" => "es",
        "en" => "en",
        "pt" => "pt-BR",
        _ => null
    };

    public static string DetectSystemLanguage() =>
        Normalize(CultureInfo.CurrentUICulture.Name) ?? Normalize(CultureInfo.CurrentCulture.Name) ?? "en";
}
