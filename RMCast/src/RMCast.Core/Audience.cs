using System.Globalization;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace RMCast.Core;

public readonly record struct Audience(int? Listeners, int? Capacity)
{
    // Public endpoints only. Keep the encoder and its credentials out of polling.
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    })
    {
        Timeout = TimeSpan.FromSeconds(5),
        MaxResponseContentBufferSize = 1024 * 1024
    };

    public static async Task<Audience> ReadAsync(CastSettings settings, CancellationToken token)
    {
        try
        {
            bool ice = settings.Protocol == CastProtocol.Icecast;
            var uri = new UriBuilder("http", settings.Host, settings.Port,
                ice ? "/status-json.xsl" : "/stats")
            {
                Query = ice ? "" : "sid=" + settings.StreamId
            };
            using var response = await Client.GetAsync(uri.Uri, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return default;
            var body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            return ice ? Icecast(body, settings.Mount) : Shoutcast(body, settings.StreamId);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
            or JsonException or XmlException or FormatException or InvalidOperationException or ArgumentException)
        {
            return default;
        }
    }

    private static int? Number(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : null;

    private static Audience Counts(string? current, string? limit) =>
        new(Number(current), Number(limit) is > 0 and var max ? max : null);

    private static Audience Icecast(string body, string mount)
    {
        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("icestats", out var stats) ||
            !stats.TryGetProperty("source", out var sources)) return default;

        if (sources.ValueKind == JsonValueKind.Array)
        {
            foreach (var source in sources.EnumerateArray())
                if (Matches(source)) return Read(source);
            return default;
        }
        return Matches(sources) ? Read(sources) : default;

        bool Matches(JsonElement source)
        {
            if (source.ValueKind != JsonValueKind.Object) return false;
            if (source.TryGetProperty("mount", out var name)) return name.ToString() == mount;
            return source.TryGetProperty("listenurl", out var url)
                && Uri.TryCreate(url.ToString(), UriKind.Absolute, out var address)
                && Uri.UnescapeDataString(address.AbsolutePath) == Uri.UnescapeDataString(mount);
        }

        static Audience Read(JsonElement source) => Counts(
            source.TryGetProperty("listeners", out var n) ? n.ToString() : null,
            source.TryGetProperty("max_listeners", out var max) ? max.ToString() : null);
    }

    private static Audience Shoutcast(string body, string streamId)
    {
        using var input = new StringReader(body);
        using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        var root = XElement.Load(reader);
        if (root.Element("STREAMID") is { } id && Number(id.Value) != Number(streamId)) return default;
        return Counts(root.Element("CURRENTLISTENERS")?.Value, root.Element("MAXLISTENERS")?.Value);
    }
}
