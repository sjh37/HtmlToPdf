namespace HtmlToPdf;

/// <summary>
///     Decides whether the rendering page may fetch a given sub-resource. This is the security boundary of the service:
///     a browser rendering submitted markup will fetch any URL that markup names, so the default answer is no.
/// </summary>
public class ResourcePolicy(IEnumerable<string> allowedHosts)
{
    private readonly IReadOnlySet<string> _allowedHosts = allowedHosts.ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Returns true when the resource may be fetched.
    /// </summary>
    /// <param name="url">
    ///     The URL the page is attempting to load.
    /// </param>
    /// <param name="isMainDocument">
    ///     True when this is the document being rendered rather than a sub-resource. The document is the markup the
    ///     caller handed us, not something fetched from the network, so it always proceeds.
    /// </param>
    public bool IsAllowed(string url, bool isMainDocument)
    {
        if (isMainDocument)
            return true;

        if (string.IsNullOrWhiteSpace(url))
            return false;

        // Inline content carries no network request, so it needs no allowlist entry and is always safe.
        if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        // HTTPS only. Permitting HTTP would let a caller downgrade an allowlisted host and reach plaintext services
        // bound to the same name inside the network.
        if (uri.Scheme != Uri.UriSchemeHttps)
            return false;

        // Exact host match, never a suffix match: "www.example.com.attacker.test" must not satisfy "www.example.com".
        return _allowedHosts.Contains(uri.Host);
    }
}