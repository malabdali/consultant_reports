namespace ReportsPortal.Core.Interfaces;

public record LinkCheckResult(bool IsValid, bool IframeBlocked, string? Detail);

public interface ILinkChecker
{
    /// <summary>
    /// Validates the URL (http/https only, no private/internal addresses unless allow-listed,
    /// redirects re-validated) and checks X-Frame-Options / CSP frame-ancestors headers.
    /// </summary>
    Task<LinkCheckResult> CheckAsync(string url, CancellationToken ct = default);
}
