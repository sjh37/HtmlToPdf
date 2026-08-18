namespace HtmlToPdf;

/// <summary>
///     A request to render a complete HTML document to PDF. The caller owns the markup entirely; this service adds
///     nothing to it and keeps no copy once the response is written.
/// </summary>
/// <param name="Html">
///     The full HTML document to render, including any inline CSS. Required.
/// </param>
/// <param name="MarginInches">
///     Uniform page margin in inches. Defaults to 0.5in to match the existing invoice layout.
/// </param>
/// <param name="PrintBackground">
///     Whether to paint CSS backgrounds and colours. Defaults to true; invoices rely on it for the header rule.
/// </param>
/// <param name="WaitForResourcesMs">
///     How long to wait after the document loads before printing, letting allowlisted images and fonts settle.
/// </param>
public record RenderRequest(
    string Html,
    double MarginInches = 0.5,
    bool PrintBackground = true,
    int WaitForResourcesMs = 1000);