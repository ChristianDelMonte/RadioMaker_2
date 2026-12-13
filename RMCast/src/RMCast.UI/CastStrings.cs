using System.Globalization;
using System.Resources;

namespace RMCast.UI;

internal sealed record CastLanguage(CultureInfo Culture, string DisplayName)
{
    public override string ToString() => DisplayName;
}

internal static class CastStrings
{
    private static readonly ResourceManager Resources = new("RMCast.UI.Strings", typeof(CastStrings).Assembly);
    private static readonly CastLanguage English = new(CultureInfo.GetCultureInfo("en"), "English");

    public static IReadOnlyList<CastLanguage> Languages { get; } =
    [
        new(CultureInfo.GetCultureInfo("es"), "Español"),
        English,
        new(CultureInfo.GetCultureInfo("pt-BR"), "Português (Brasil)")
    ];

    public static CastLanguage ResolveLanguage(string? code)
    {
        var language = code?.Split('-', 2)[0];
        return Languages.FirstOrDefault(option =>
            string.Equals(option.Culture.TwoLetterISOLanguageName, language, StringComparison.OrdinalIgnoreCase))
            ?? English;
    }

    public static string Get(string key, CastLanguage? language) =>
        Resources.GetString(key, (language ?? English).Culture) ?? key;
}
