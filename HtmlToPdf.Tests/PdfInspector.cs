using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HtmlToPdf.Tests;

/// <summary>
///     Reads the handful of facts about a PDF that can be established from the raw bytes without a parsing library.
///     Chrome writes its page tree and media boxes uncompressed, so the page count and page dimensions are directly
///     readable; anything beyond that (extracting rendered text, for instance) would need a real PDF reader.
/// </summary>
public static class PdfInspector
{
    // A4 in PostScript points. Chrome emits 595.92 x 841.92 rather than the nominal 595.28 x 841.89, so comparisons
    // need a tolerance of a point or so rather than an exact match.
    public const double A4WidthPoints = 595.28;
    public const double A4HeightPoints = 841.89;

    /// <summary>
    ///     True when the bytes start with a PDF header and end with the end-of-file marker, which together mean the
    ///     writer completed rather than producing a truncated file.
    /// </summary>
    public static bool IsWellFormed(byte[] pdf)
    {
        if (pdf.Length < 32)
            return false;

        var header = Encoding.ASCII.GetString(pdf, 0, 5);
        var tail = Encoding.ASCII.GetString(pdf, Math.Max(0, pdf.Length - 32), Math.Min(32, pdf.Length));

        return header == "%PDF-" && tail.Contains("%%EOF");
    }

    /// <summary>
    ///     The number of pages, read from the /Count entry of the page tree root.
    /// </summary>
    public static int PageCount(byte[] pdf)
    {
        var text = Encoding.Latin1.GetString(pdf);

        var pageTree = Regex.Match(text, @"/Type\s*/Pages\b[^>]*?/Count\s+(\d+)", RegexOptions.Singleline);

        if (pageTree.Success)
            return int.Parse(pageTree.Groups[1].Value, CultureInfo.InvariantCulture);

        // Fall back to counting leaf page objects. The negative lookahead keeps /Pages from being counted as /Page.
        return Regex.Matches(text, @"/Type\s*/Page(?![s])").Count;
    }

    /// <summary>
    ///     Every distinct page size in the document, in points, taken from the /MediaBox entries.
    /// </summary>
    public static IReadOnlyList<(double Width, double Height)> PageSizes(byte[] pdf)
    {
        var text = Encoding.Latin1.GetString(pdf);

        return Regex.Matches(text, @"/MediaBox\s*\[\s*([\d.\-]+)\s+([\d.\-]+)\s+([\d.\-]+)\s+([\d.\-]+)\s*\]")
            .Select(m =>
            {
                var left = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                var bottom = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                var right = double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                var top = double.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);

                return (Width: right - left, Height: top - bottom);
            })
            .Distinct()
            .ToList();
    }

    /// <summary>
    ///     True when every page is A4 in portrait, within the supplied tolerance in points.
    /// </summary>
    public static bool AllPagesAreA4(byte[] pdf, double tolerancePoints = 1.0)
    {
        var sizes = PageSizes(pdf);

        return sizes.Count > 0
               && sizes.All(s => Math.Abs(s.Width - A4WidthPoints) <= tolerancePoints
                                 && Math.Abs(s.Height - A4HeightPoints) <= tolerancePoints);
    }
}
