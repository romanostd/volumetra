using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;

namespace Volumetra.Common;

public static class ClientNetwork
{
    private const int HomePrefixLength = 64;

    private static readonly IPNetwork[] Internal =
    [
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("::1/128"),
        IPNetwork.Parse("fc00::/7"),
        IPNetwork.Parse("fe80::/10"),
    ];

    public static string? Of(HttpContext context) => Of(context.Connection.RemoteIpAddress);

    public static string? Of(IPAddress? address)
    {
        if (address is null)
        {
            return null;
        }

        var actual = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        if (Internal.Any(network => network.Contains(actual)))
        {
            return null;
        }

        return actual.AddressFamily == AddressFamily.InterNetworkV6 ? HomePrefix(actual) : actual.ToString();
    }

    private static string HomePrefix(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        bytes.AsSpan(HomePrefixLength / 8).Clear();
        return new IPNetwork(new IPAddress(bytes), HomePrefixLength).ToString();
    }
}
