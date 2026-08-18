namespace HtmlToPdf.Tests;

/// <summary>
///     Finds a Chrome installation for the rendering tests. Honours Renderer__ExecutablePath first so CI can point at
///     the browser inside the container image, then falls back to the usual install locations.
/// </summary>
public static class ChromeLocator
{
    private static readonly string[] CandidatePaths =
    [
        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
        "/usr/bin/google-chrome-stable",
        "/usr/bin/google-chrome",
        "/usr/bin/chromium",
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
    ];

    /// <summary>
    ///     The path to a usable Chrome executable, or null when none is installed.
    /// </summary>
    public static string? Find()
    {
        var configured = Environment.GetEnvironmentVariable("Renderer__ExecutablePath");

        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
            return configured;

        return CandidatePaths.FirstOrDefault(File.Exists);
    }
}
