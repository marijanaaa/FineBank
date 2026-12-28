using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api;

public abstract class ApiTestBase
{
    protected const string Password = "correct-horse-battery";

    protected static ApiFactory Api => TestDatabase.Api;

    protected HttpClient Browser { get; private set; } = null!;

    protected string Email { get; private set; } = null!;

    [SetUp]
    public void OpenBrowser()
    {
        Browser = Api.CreateBrowser();
        Email = $"user-{Guid.NewGuid():N}@example.com";
    }

    [TearDown]
    public void CloseBrowser() => Browser.Dispose();

    protected Task<HttpResponseMessage> RegisterAsync(string? email = null, string password = Password) =>
        Browser.PostAsJsonAsync("/api/auth/register", new { fullName = "Ana Smith", email = email ?? Email, password });

    protected Task<HttpResponseMessage> LogInAsync(
        string password = Password, bool keepSignedIn = false, HttpClient? browser = null) =>
        (browser ?? Browser).PostAsJsonAsync("/api/auth/login", new { email = Email, password, keepSignedIn });

    protected static Task<HttpResponseMessage> GetMeAsync(HttpClient browser) => browser.GetAsync("/api/users/me");

    protected async Task GivenRegisteredUserAsync() => (await RegisterAsync()).EnsureSuccessStatusCode();

    protected async Task GivenLoggedInUserAsync(bool keepSignedIn = false)
    {
        await GivenRegisteredUserAsync();
        (await LogInAsync(keepSignedIn: keepSignedIn)).EnsureSuccessStatusCode();
    }

    protected async Task<string> GivenPasswordResetTokenAsync()
    {
        var sentBefore = Api.Emails.SentTo(Email).Count;
        (await Browser.PostAsJsonAsync("/api/auth/forgot-password", new { email = Email })).EnsureSuccessStatusCode();

        Assert.That(() => Api.Emails.SentTo(Email).Count, Is.EqualTo(sentBefore + 1).After(5000, 20));
        return Uri.UnescapeDataString(Regex.Match(Api.Emails.SentTo(Email)[^1].Body, @"&token=(\S+)").Groups[1].Value);
    }
}
