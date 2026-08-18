using Microsoft.Extensions.Options;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using System.Globalization;

namespace HtmlToPdf;

/// <summary>
///     Renders HTML to PDF with headless Chromium. One browser instance is shared across requests because launching
///     Chromium costs seconds, while a page is cheap; each request gets its own page so concurrent renders cannot see
///     each other's DOM.
/// </summary>
public class PdfRenderer(IOptions<RendererOptions> options, ResourcePolicy resourcePolicy, ILogger<PdfRenderer> logger)
    : IPdfRenderer, IAsyncDisposable
{
    private readonly SemaphoreSlim _launchLock = new(1, 1);
    private readonly RendererOptions _options = options.Value;
    private IBrowser? _browser;

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
            await _browser.DisposeAsync();

        _launchLock.Dispose();
        GC.SuppressFinalize(this);
    }

    public async Task<byte[]> RenderAsync(RenderRequest request, CancellationToken cancellationToken)
    {
        var browser = await GetBrowserAsync(cancellationToken);

        await using var page = await browser.NewPageAsync();
        page.DefaultTimeout = 60_000;

        await BlockDisallowedResourcesAsync(page);

        await page.SetContentAsync(request.Html, new SetContentOptions
        {
            WaitUntil = [WaitUntilNavigation.Load],
            CancellationToken = cancellationToken
        });

        // SetContentAsync resolves on load, but webfonts and allowlisted images can still be settling. The original
        // Functions implementation waited a flat second here and the invoice layout was tuned against that.
        if (request.WaitForResourcesMs > 0)
            await Task.Delay(request.WaitForResourcesMs, cancellationToken);

        var margin = $"{request.MarginInches.ToString(CultureInfo.InvariantCulture)}in";

        return await page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A4,
            PrintBackground = request.PrintBackground,
            MarginOptions = new MarginOptions { Top = margin, Bottom = margin, Left = margin, Right = margin }
        });
    }

    /// <summary>
    ///     Aborts every sub-resource the page tries to fetch unless its host is allowlisted. Without this the service
    ///     is an open Chromium that will fetch any URL a caller embeds, including cloud metadata endpoints and anything
    ///     else reachable from the container.
    /// </summary>
    private async Task BlockDisallowedResourcesAsync(IPage page)
    {
        await page.SetRequestInterceptionAsync(true);

        page.Request += async (_, e) =>
        {
            try
            {
                var url = e.Request.Url;

                if (resourcePolicy.IsAllowed(url, e.Request.ResourceType == ResourceType.Document))
                {
                    await e.Request.ContinueAsync();
                    return;
                }

                logger.LogWarning("Blocked sub-resource {Url}", url);
                await e.Request.AbortAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Request interception failed");
            }
        };
    }

    private async Task<IBrowser> GetBrowserAsync(CancellationToken cancellationToken)
    {
        if (_browser is { IsConnected: true })
            return _browser;

        await _launchLock.WaitAsync(cancellationToken);
        try
        {
            if (_browser is { IsConnected: true })
                return _browser;

            if (_browser is not null)
            {
                logger.LogWarning("Chromium is no longer connected, relaunching");
                await _browser.DisposeAsync();
                _browser = null;
            }

            logger.LogInformation("Launching Chromium from {Path}", _options.ExecutablePath);

            _browser = await Puppeteer.LaunchAsync(new LaunchOptions
            {
                ExecutablePath = _options.ExecutablePath,
                Headless = true,
                Timeout = 60_000,
                Args =
                [
                    // Chromium's sandbox needs privileges the container deliberately does not grant. The container
                    // boundary is the isolation here, and the page never runs caller-supplied script we care about.
                    "--no-sandbox",
                    "--disable-setuid-sandbox",
                    // /dev/shm is small in containers; without this Chromium crashes rendering larger documents.
                    "--disable-dev-shm-usage",
                    "--disable-gpu",
                    "--no-first-run",
                    "--disable-extensions",
                    "--disable-background-networking"
                ]
            });

            logger.LogInformation("Chromium launched");
            return _browser;
        }
        finally
        {
            _launchLock.Release();
        }
    }
}