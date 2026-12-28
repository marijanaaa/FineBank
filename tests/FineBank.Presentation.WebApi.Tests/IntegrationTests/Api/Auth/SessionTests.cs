using System.Net;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Auth;

[TestFixture]
public class SessionTests : ApiTestBase
{
    private ApiFactory _api = null!;

    [OneTimeSetUp]
    public void StartApi() => _api = new ApiFactory(TestDatabase.ConnectionString);

    [OneTimeTearDown]
    public async Task StopApi() => await _api.DisposeAsync();

    [Test]
    public async Task Given_NoLogin_When_AProtectedPageIsRequested_Then_ReturnsUnauthorized()
    {
        var response = await GetMeAsync(Browser);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Given_LoggedInUser_When_DataIsRequested_Then_TheBrowserMayNotStoreIt()
    {
        await GivenLoggedInUserAsync();

        var response = await GetMeAsync(Browser);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain(Email));
        Assert.That(response.Headers.CacheControl?.NoStore, Is.True);
    }

    [Test]
    public async Task Given_CopiedCookie_When_TheUserLogsOut_Then_TheCopyStopsWorkingToo()
    {
        await GivenRegisteredUserAsync();
        var cookie = (await LogInAsync()).Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        using var otherBrowser = Api.CreateBrowser();
        otherBrowser.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.That((await GetMeAsync(otherBrowser)).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var logout = await Browser.PostAsync("/api/auth/logout", null);

        Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await GetMeAsync(Browser)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await GetMeAsync(otherBrowser)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase(false, HttpStatusCode.Unauthorized)]
    [TestCase(true, HttpStatusCode.OK)]
    public async Task Given_LoggedInUser_When_InactiveFor15Minutes_Then_OnlyKeepSignedInStaysLoggedIn(
        bool keepSignedIn, HttpStatusCode expected)
    {
        await GivenRegisteredUserAsync();
        using var browser = _api.CreateBrowser();
        await LogInAsync(keepSignedIn: keepSignedIn, browser: browser);

        _api.Clock.Advance(TimeSpan.FromMinutes(15));

        Assert.That((await GetMeAsync(browser)).StatusCode, Is.EqualTo(expected));
    }

    [Test]
    public async Task Given_ActiveUser_When_MoreThan15MinutesPassInTotal_Then_StaysLoggedIn()
    {
        await GivenRegisteredUserAsync();
        using var browser = _api.CreateBrowser();
        await LogInAsync(browser: browser);

        _api.Clock.Advance(TimeSpan.FromMinutes(10));
        await GetMeAsync(browser);
        _api.Clock.Advance(TimeSpan.FromMinutes(10));

        Assert.That((await GetMeAsync(browser)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_KeepSignedIn_When_SevenDaysPass_Then_IsLoggedOut()
    {
        await GivenRegisteredUserAsync();
        using var browser = _api.CreateBrowser();
        await LogInAsync(keepSignedIn: true, browser: browser);

        _api.Clock.Advance(TimeSpan.FromDays(7));

        Assert.That((await GetMeAsync(browser)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}
