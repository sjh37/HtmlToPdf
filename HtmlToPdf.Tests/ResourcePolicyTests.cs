using NUnit.Framework;

namespace HtmlToPdf.Tests;

public class ResourcePolicyTests
{
    private const string AllowedHost = "www.example.com";

    private static ResourcePolicy PolicyAllowing(params string[] hosts)
    {
        return new ResourcePolicy(hosts);
    }

    [Test]
    public void IsAllowed_MainDocument_ReturnsTrue()
    {
        var policy = PolicyAllowing();

        var allowed = policy.IsAllowed("about:blank", true);

        Assert.That(allowed, Is.True);
    }

    [Test]
    public void IsAllowed_DataUri_ReturnsTrue()
    {
        var policy = PolicyAllowing();

        var allowed = policy.IsAllowed("data:image/png;base64,iVBORw0KGgo=", false);

        Assert.That(allowed, Is.True);
    }

    [Test]
    public void IsAllowed_AllowlistedHttpsHost_ReturnsTrue()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed($"https://{AllowedHost}/logo.png", false);

        Assert.That(allowed, Is.True);
    }

    [Test]
    public void IsAllowed_AllowlistedHostInDifferentCase_ReturnsTrue()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed("https://WWW.EXAMPLE.COM/logo.png", false);

        Assert.That(allowed, Is.True);
    }

    [Test]
    public void IsAllowed_HostNotOnAllowlist_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed("https://cdn.attacker.test/payload.png", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_AllowlistedHostOverPlainHttp_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed($"http://{AllowedHost}/logo.png", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_HostWithAllowlistedPrefix_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed($"https://{AllowedHost}.attacker.test/logo.png", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_SubdomainOfAllowlistedHost_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed($"https://images.{AllowedHost}/logo.png", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_CloudMetadataEndpoint_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed("http://169.254.169.254/metadata/instance", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_FileScheme_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed("file:///etc/passwd", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_EmptyAllowlist_BlocksHttpsResource()
    {
        var policy = PolicyAllowing();

        var allowed = policy.IsAllowed($"https://{AllowedHost}/logo.png", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_MalformedUrl_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed("not a url", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_EmptyUrl_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        var allowed = policy.IsAllowed("", false);

        Assert.That(allowed, Is.False);
    }

    [Test]
    public void IsAllowed_UserInfoPointingAtAllowlistedHost_ReturnsFalse()
    {
        var policy = PolicyAllowing(AllowedHost);

        // The credential segment is not the host. Uri resolves this to attacker.test, and so must the policy.
        var allowed = policy.IsAllowed($"https://{AllowedHost}@attacker.test/logo.png", false);

        Assert.That(allowed, Is.False);
    }
}