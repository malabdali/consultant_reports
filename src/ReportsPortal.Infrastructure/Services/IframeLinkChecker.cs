using System.Net;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ReportsPortal.Core.Interfaces;
using ReportsPortal.Infrastructure.Data;

namespace ReportsPortal.Infrastructure.Services;

/// <summary>
/// Server-side check run when a LINK title is saved. Validates the scheme, blocks private and
/// internal addresses (checked at connect time, so DNS rebinding cannot bypass it), follows
/// redirects manually with re-validation, and inspects X-Frame-Options and CSP frame-ancestors.
/// </summary>
public class IframeLinkChecker(AppDbContext db, ILogger<IframeLinkChecker> logger) : ILinkChecker
{
    private const int MaxRedirects = 5;

    public async Task<LinkCheckResult> CheckAsync(string url, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return new LinkCheckResult(false, true, "InvalidScheme");

        var allowedHosts = await db.AllowedHosts.AsNoTracking()
            .Select(h => h.Host.ToLower()).ToListAsync(ct);

        using var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            ConnectCallback = async (context, token) =>
            {
                var host = context.DnsEndPoint.Host;
                var addresses = IPAddress.TryParse(host, out var literal)
                    ? [literal]
                    : await Dns.GetHostAddressesAsync(host, token);
                if (addresses.Length == 0)
                    throw new HttpRequestException("DNS resolution failed.");

                var allowListed = allowedHosts.Contains(host.ToLowerInvariant());
                var address = addresses.FirstOrDefault(a => allowListed || !IsPrivateOrInternal(a))
                    ?? throw new HttpRequestException("BlockedPrivateAddress");

                var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), token);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }
        };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ReportsPortal-LinkChecker/1.0");

        try
        {
            var current = uri;
            for (var hop = 0; hop <= MaxRedirects; hop++)
            {
                ct.ThrowIfCancellationRequested();
                using var response = await SendAsync(client, current, ct);

                if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is not null)
                {
                    var next = response.Headers.Location.IsAbsoluteUri
                        ? response.Headers.Location
                        : new Uri(current, response.Headers.Location);
                    if (next.Scheme != Uri.UriSchemeHttp && next.Scheme != Uri.UriSchemeHttps)
                        return new LinkCheckResult(false, true, "InvalidRedirectScheme");
                    current = next;
                    continue;
                }

                return InspectHeaders(response);
            }
            return new LinkCheckResult(true, true, "TooManyRedirects");
        }
        catch (HttpRequestException ex) when (FindMessage(ex, "BlockedPrivateAddress"))
        {
            return new LinkCheckResult(false, true, "BlockedPrivateAddress");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            logger.LogWarning(ex, "Link check failed for {Url}", url);
            // Unreachable from the server does not necessarily mean unreachable from the browser:
            // keep the link but flag the frame as potentially blocked.
            return new LinkCheckResult(true, true, "Unreachable");
        }
    }

    private static bool FindMessage(Exception ex, string text)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
            if (e.Message.Contains(text, StringComparison.Ordinal))
                return true;
        return false;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Uri uri, CancellationToken ct)
    {
        // Prefer HEAD; fall back to GET (headers only) when the server rejects it.
        using var head = new HttpRequestMessage(HttpMethod.Head, uri);
        var response = await client.SendAsync(head, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented)
        {
            response.Dispose();
            using var get = new HttpRequestMessage(HttpMethod.Get, uri);
            response = await client.SendAsync(get, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        return response;
    }

    private static LinkCheckResult InspectHeaders(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("X-Frame-Options", out var xfo))
        {
            var value = string.Join(",", xfo);
            return new LinkCheckResult(true, true, $"X-Frame-Options: {value}");
        }

        var cspValues = new List<string>();
        if (response.Headers.TryGetValues("Content-Security-Policy", out var csp))
            cspValues.AddRange(csp);
        if (response.Content.Headers.TryGetValues("Content-Security-Policy", out var cspContent))
            cspValues.AddRange(cspContent);

        foreach (var policy in cspValues)
        {
            var directive = policy.Split(';', StringSplitOptions.TrimEntries)
                .FirstOrDefault(d => d.StartsWith("frame-ancestors", StringComparison.OrdinalIgnoreCase));
            if (directive is null) continue;
            var sources = directive["frame-ancestors".Length..].Trim();
            // Anything other than a wildcard means our origin is very likely not allowed.
            if (sources != "*")
                return new LinkCheckResult(true, true, $"CSP {directive}");
        }

        return new LinkCheckResult(true, false, null);
    }

    internal static bool IsPrivateOrInternal(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();

        if (IPAddress.IsLoopback(address)) return true;

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] switch
            {
                0 => true,
                10 => true,                                  // 10.0.0.0/8
                100 when b[1] >= 64 && b[1] <= 127 => true,  // 100.64.0.0/10 CGNAT
                127 => true,
                169 when b[1] == 254 => true,                // link-local incl. 169.254.169.254 metadata
                172 when b[1] >= 16 && b[1] <= 31 => true,   // 172.16.0.0/12
                192 when b[1] == 168 => true,                // 192.168.0.0/16
                192 when b[1] == 0 && b[2] == 0 => true,     // 192.0.0.0/24
                198 when b[1] is 18 or 19 => true,           // 198.18.0.0/15 benchmarking
                >= 224 => true,                              // multicast + reserved
                _ => false
            };
        }

        return address.IsIPv6LinkLocal
               || address.IsIPv6SiteLocal
               || address.IsIPv6Multicast
               || address.Equals(IPAddress.IPv6Any)
               || (address.GetAddressBytes()[0] & 0xFE) == 0xFC; // fc00::/7 unique local
    }
}
