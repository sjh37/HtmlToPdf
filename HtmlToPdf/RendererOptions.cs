namespace HtmlToPdf;

/// <summary>
///     Configuration for the renderer, bound from the "Renderer" configuration section. In Azure Container Apps these
///     arrive as environment variables, for example Renderer__ApiKey.
/// </summary>
public class RendererOptions
{
    public const string SectionName = "Renderer";

    /// <summary>
    ///     Shared secret required in the X-Render-Key header. The service refuses to start without one, so a
    ///     misconfigured deployment fails loudly rather than exposing an open browser to the internet.
    /// </summary>
    public string ApiKey { get; init; } = "";

    /// <summary>
    ///     Comma-separated hosts whose sub-resources the page may load, for example "www.example.com". Anything
    ///     not listed is aborted. Empty means data: URIs only, which is the safe default for untrusted markup.
    /// </summary>
    public string AllowedResourceHosts { get; init; } = "";

    /// <summary>
    ///     Path to the Chromium executable. The container image sets this to the distribution package so we never fall
    ///     back to downloading a browser at runtime.
    /// </summary>
    public string ExecutablePath { get; init; } = "";

    /// <summary>
    ///     Largest accepted HTML payload in bytes. Guards against a caller pushing something that exhausts the
    ///     instance's memory while Chromium lays it out.
    /// </summary>
    public int MaxHtmlBytes { get; init; } = 5 * 1024 * 1024;

    public IReadOnlySet<string> ParseAllowedHosts()
    {
        return AllowedResourceHosts
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}