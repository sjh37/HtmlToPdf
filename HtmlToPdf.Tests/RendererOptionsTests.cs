using NUnit.Framework;

namespace HtmlToPdf.Tests;

public class RendererOptionsTests
{
    [Test]
    public void ParseAllowedHosts_NotConfigured_ReturnsEmptySet()
    {
        var options = new RendererOptions();

        var hosts = options.ParseAllowedHosts();

        Assert.That(hosts, Is.Empty);
    }

    [Test]
    public void ParseAllowedHosts_SingleHost_ReturnsThatHost()
    {
        var options = new RendererOptions { AllowedResourceHosts = "www.example.com" };

        var hosts = options.ParseAllowedHosts();

        Assert.That(hosts, Is.EquivalentTo(new[] { "www.example.com" }));
    }

    [Test]
    public void ParseAllowedHosts_MultipleHosts_ReturnsEach()
    {
        var options = new RendererOptions { AllowedResourceHosts = "www.example.com,fonts.example.com" };

        var hosts = options.ParseAllowedHosts();

        Assert.That(hosts, Is.EquivalentTo(new[] { "www.example.com", "fonts.example.com" }));
    }

    [Test]
    public void ParseAllowedHosts_HostsPaddedWithWhitespace_TrimsEach()
    {
        var options = new RendererOptions { AllowedResourceHosts = " www.example.com , fonts.example.com " };

        var hosts = options.ParseAllowedHosts();

        Assert.That(hosts, Is.EquivalentTo(new[] { "www.example.com", "fonts.example.com" }));
    }

    [Test]
    public void ParseAllowedHosts_TrailingSeparator_IgnoresEmptyEntry()
    {
        var options = new RendererOptions { AllowedResourceHosts = "www.example.com,," };

        var hosts = options.ParseAllowedHosts();

        Assert.That(hosts, Is.EquivalentTo(new[] { "www.example.com" }));
    }

    [Test]
    public void ParseAllowedHosts_HostInDifferentCase_MatchesCaseInsensitively()
    {
        var options = new RendererOptions { AllowedResourceHosts = "WWW.EXAMPLE.COM" };

        var hosts = options.ParseAllowedHosts();

        Assert.That(hosts.Contains("www.example.com"), Is.True);
    }
}