namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api;

[TestFixture]
public class SecurityHeadersTests : ApiTestBase
{
    [Test]
    public async Task Given_AnyRequest_When_Handled_Then_TheResponseHasProtectiveHeaders()
    {
        var response = await Browser.GetAsync("/api/users/me");

        Assert.That(response.Headers.GetValues("X-Content-Type-Options"), Is.EqualTo(new[] { "nosniff" }));
        Assert.That(response.Headers.GetValues("X-Frame-Options"), Is.EqualTo(new[] { "DENY" }));
        Assert.That(response.Headers.GetValues("Referrer-Policy"), Is.EqualTo(new[] { "no-referrer" }));
        Assert.That(
            response.Headers.GetValues("Content-Security-Policy").Single(),
            Does.Contain("default-src 'none'"));
    }

    [Test]
    public async Task Given_SwaggerIsOn_When_TheSwaggerPageIsRequested_Then_ItHasNoRestrictiveContentSecurityPolicy()
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString, isSwaggerEnabled: true);
        using var browser = api.CreateBrowser();

        var response = await browser.GetAsync("/swagger/index.html");

        Assert.That(response.Headers.Contains("Content-Security-Policy"), Is.False);
    }
}
