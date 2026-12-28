using System.Net;
using ReportsPortal.Infrastructure.Services;
using Xunit;

namespace ReportsPortal.Tests;

public class LinkCheckerTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.5")]
    [InlineData("172.16.1.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")] // cloud metadata
    [InlineData("100.64.0.1")]      // CGNAT
    [InlineData("0.0.0.0")]
    [InlineData("::1")]
    [InlineData("fc00::1")]
    [InlineData("fe80::1")]
    public void Private_and_internal_addresses_are_blocked(string ip)
    {
        Assert.True(IframeLinkChecker.IsPrivateOrInternal(IPAddress.Parse(ip)));
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("93.184.216.34")]
    [InlineData("2606:4700::6810:84e5")]
    public void Public_addresses_are_allowed(string ip)
    {
        Assert.False(IframeLinkChecker.IsPrivateOrInternal(IPAddress.Parse(ip)));
    }

    [Fact]
    public void Ipv4_mapped_ipv6_private_address_is_blocked()
    {
        Assert.True(IframeLinkChecker.IsPrivateOrInternal(IPAddress.Parse("::ffff:192.168.0.1")));
    }
}
