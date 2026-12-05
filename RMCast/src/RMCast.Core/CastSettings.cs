using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace RMCast.Core;

public enum CastProtocol { Icecast, Shoutcast }

public sealed record CastSettings(CastProtocol Protocol, string Host, int Port,
    string Mount, string StreamId, string User, string Name, int Bitrate)
{
    public static CastSettings Default { get; } = new(
        CastProtocol.Icecast, "localhost", 8000, "/live.mp3", "1", "", "RadioMaker", 128);

    public string? ValidationError()
    {
        if (Host.Length == 0 || Uri.CheckHostName(Host) == UriHostNameType.Unknown || Port is < 1 or > 65535)
            return "InvalidServer";

        if (Protocol == CastProtocol.Icecast &&
            (Mount.Length < 2 || Mount[0] != '/' || Mount[1] == '/' ||
             Mount.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '#' or '?' or '\\')))
            return "InvalidMount";

        if (Protocol == CastProtocol.Shoutcast &&
            (!int.TryParse(StreamId, NumberStyles.None, CultureInfo.InvariantCulture, out var sid) || sid < 1))
            return "InvalidStreamId";

        if (User.Contains(':') || User.Any(char.IsControl) || Name.Any(char.IsControl))
            return "InvalidDetails";

        return Bitrate is 64 or 96 or 128 or 160 or 192 or 256 or 320 ? null : "InvalidBitrate";
    }

    internal string Endpoint
    {
        get
        {
            string host = Host.Trim('[', ']');
            if (IPAddress.TryParse(host, out var address) && address.AddressFamily == AddressFamily.InterNetworkV6)
                host = $"[{host}]";

            string target = Protocol == CastProtocol.Icecast ? Mount : $",{StreamId}";
            return $"{host}:{Port.ToString(CultureInfo.InvariantCulture)}{target}";
        }
    }

    internal string Credentials(string password)
    {
        if (User.Length != 0) return $"{User}:{password}";
        return Protocol == CastProtocol.Icecast ? $"source:{password}" : password;
    }
}
