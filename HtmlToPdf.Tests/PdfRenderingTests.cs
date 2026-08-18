using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace HtmlToPdf.Tests;

/// <summary>
///     Renders the sample documents with a real browser and checks the resulting PDFs. These need Chrome on the
///     machine, so they are categorised separately from the unit tests and are skipped rather than failed when it is
///     absent. Every rendered PDF is attached to the test result so the visual outcome can be inspected by a human -
///     the assertions establish that the document is structurally right, not that it looks right.
/// </summary>
[Category("Integration")]
public class PdfRenderingTests
{
    private const string OutputFolderName = "RenderedPdfs";

    private string _chromePath = "";
    private string _outputFolder = "";
    private PdfRenderer _renderer = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _chromePath = ChromeLocator.Find() ?? "";

        if (_chromePath.Length == 0)
            return;

        _outputFolder = Path.Combine(TestContext.CurrentContext.WorkDirectory, OutputFolderName);
        Directory.CreateDirectory(_outputFolder);

        var options = Options.Create(new RendererOptions { ExecutablePath = _chromePath });

        // The samples are entirely self-contained, so an empty allowlist is the honest configuration: if a sample ever
        // grows an external reference, these tests will show it missing rather than silently fetching it.
        _renderer = new PdfRenderer(options, new ResourcePolicy([]), NullLogger<PdfRenderer>.Instance);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_renderer is not null)
            await _renderer.DisposeAsync();
    }

    [SetUp]
    public void SetUp()
    {
        if (_chromePath.Length == 0)
            Assert.Ignore("No Chrome installation found. Set Renderer__ExecutablePath to run the rendering tests.");
    }

    [Test]
    public async Task RenderAsync_Invoice_ProducesAWellFormedPdf()
    {
        var request = new RenderRequest(ReadSample("invoice.html"));

        var pdf = await _renderer.RenderAsync(request, CancellationToken.None);

        Assert.That(PdfInspector.IsWellFormed(pdf), Is.True, "PDF header or EOF marker missing");
    }

    [Test]
    public async Task RenderAsync_Invoice_ProducesSinglePage()
    {
        var request = new RenderRequest(ReadSample("invoice.html"));

        var pdf = await _renderer.RenderAsync(request, CancellationToken.None);

        Attach(pdf, "invoice.pdf");
        Assert.That(PdfInspector.PageCount(pdf), Is.EqualTo(1));
    }

    [Test]
    public async Task RenderAsync_Invoice_ProducesA4Pages()
    {
        var request = new RenderRequest(ReadSample("invoice.html"));

        var pdf = await _renderer.RenderAsync(request, CancellationToken.None);

        Assert.That(PdfInspector.AllPagesAreA4(pdf), Is.True,
            $"Page sizes were {string.Join(", ", PdfInspector.PageSizes(pdf))}");
    }

    [Test]
    public async Task RenderAsync_BillingStatement_ProducesTwoPages()
    {
        var request = new RenderRequest(ReadSample("statement.html"));

        var pdf = await _renderer.RenderAsync(request, CancellationToken.None);

        Attach(pdf, "statement.pdf");
        Assert.That(PdfInspector.PageCount(pdf), Is.EqualTo(2));
    }

    [Test]
    public async Task RenderAsync_BillingStatement_ProducesA4Pages()
    {
        var request = new RenderRequest(ReadSample("statement.html"));

        var pdf = await _renderer.RenderAsync(request, CancellationToken.None);

        Assert.That(PdfInspector.AllPagesAreA4(pdf), Is.True,
            $"Page sizes were {string.Join(", ", PdfInspector.PageSizes(pdf))}");
    }

    [Test]
    public async Task RenderAsync_LargerMargin_ProducesMorePages()
    {
        var html = ReadSample("statement.html");

        var normal = await _renderer.RenderAsync(new RenderRequest(html, MarginInches: 0.5), CancellationToken.None);
        var wide = await _renderer.RenderAsync(new RenderRequest(html, MarginInches: 1.5), CancellationToken.None);

        // Proves the margin is actually applied rather than silently ignored: less usable height means more pages.
        Assert.That(PdfInspector.PageCount(wide), Is.GreaterThan(PdfInspector.PageCount(normal)));
    }

    [Test]
    public async Task RenderAsync_DocumentReferencingBlockedHost_StillProducesAPdf()
    {
        const string html = """
                            <html><body>
                            <h1>Blocked resource test</h1>
                            <img src="https://cdn.attacker.test/tracker.png" alt="blocked" />
                            </body></html>
                            """;

        var pdf = await _renderer.RenderAsync(new RenderRequest(html), CancellationToken.None);

        // A blocked sub-resource must degrade the page, never fail the render.
        Assert.That(PdfInspector.IsWellFormed(pdf), Is.True);
    }

    private static string ReadSample(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", fileName));

    private void Attach(byte[] pdf, string fileName)
    {
        var path = Path.Combine(_outputFolder, fileName);

        File.WriteAllBytes(path, pdf);
        TestContext.AddTestAttachment(path, $"{fileName} ({pdf.Length:N0} bytes)");
        TestContext.Out.WriteLine($"Wrote {path}");
    }
}
