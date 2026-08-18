namespace HtmlToPdf;

/// <summary>
///     Renders complete HTML documents to PDF using a long-lived headless Chromium instance.
/// </summary>
public interface IPdfRenderer
{
    Task<byte[]> RenderAsync(RenderRequest request, CancellationToken cancellationToken);
}