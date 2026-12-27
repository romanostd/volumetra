using System.Net;
using Volumetra.Common;
using Xunit;

namespace Volumetra.Api.Tests;

public sealed class ClientNetworkTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:3:4:5:6", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:ffff::1", "2001:db8:1:2::/64")]
    public void Address_is_reduced_to_the_network_of_one_customer(string address, string network) =>
        Assert.Equal(network, ClientNetwork.Of(IPAddress.Parse(address)));

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("10.0.0.4")]
    [InlineData("::ffff:10.0.0.4")]
    [InlineData("fd00::1")]
    public void Address_of_a_proxy_is_not_taken_for_a_customer(string address) =>
        Assert.Null(ClientNetwork.Of(IPAddress.Parse(address)));
}
