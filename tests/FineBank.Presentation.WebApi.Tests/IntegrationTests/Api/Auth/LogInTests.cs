using System.Net;
using System.Net.Http.Json;

using FineBank.Presentation.WebApi.Authentication;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Auth;

[TestFixture]
public class LogInTests : ApiTestBase
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Given_CorrectPassword_When_LoginIsCalled_Then_SetsASecureCookie(bool keepSignedIn)
    {
        await GivenRegisteredUserAsync();

        var response = await LogInAsync(keepSignedIn: keepSignedIn);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        Assert.That(cookie, Does.StartWith(SessionAuthenticationExtensions.CookieName));
        Assert.That(cookie, Does.Contain("secure").And.Contain("httponly").And.Contain("samesite=strict"));

        Assert.That(cookie.Contains("expires="), Is.EqualTo(keepSignedIn));
    }

    [Test]
    public async Task Given_WrongPassword_When_LoginIsCalled_Then_ReturnsTheSameErrorAsForAnUnknownEmail()
    {
        var unknownEmail = await LogInAsync();
        await GivenRegisteredUserAsync();

        var wrongPassword = await LogInAsync("wrong-password");

        Assert.That(wrongPassword.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(unknownEmail.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await GetDetailAsync(wrongPassword), Is.Not.Empty.And.EqualTo(await GetDetailAsync(unknownEmail)));
    }

    [Test]
    public async Task Given_FiveFailedAttempts_When_LoginIsCalledWithTheCorrectPassword_Then_ItIsRefused()
    {
        await GivenRegisteredUserAsync();
        for (var i = 0; i < 5; i++)
            await LogInAsync("wrong-password");

        var response = await LogInAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Given_FourFailedAttempts_When_LoginIsCalledWithTheCorrectPassword_Then_ItSucceeds()
    {
        await GivenRegisteredUserAsync();
        for (var i = 0; i < 4; i++)
            await LogInAsync("wrong-password");

        var response = await LogInAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_RequestLimitReached_When_LoginIsCalledFromManyAccounts_Then_ReturnsTooManyRequests()
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString, loginAttemptsPerFiveMinutes: 1);
        using var browser = api.CreateBrowser();
        await browser.PostAsJsonAsync("/api/auth/login", new { email = "first@example.com", password = "wrong" });

        var response = await browser.PostAsJsonAsync(
            "/api/auth/login", new { email = "second@example.com", password = "wrong" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
    }

    [Test]
    public async Task Given_DifferentForwardedAddresses_When_LoginIsCalledFromBoth_Then_EachHasItsOwnLimit()
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString, loginAttemptsPerFiveMinutes: 1);
        using var first = api.CreateBrowser();
        first.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.1");
        using var second = api.CreateBrowser();
        second.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.2");
        await first.PostAsJsonAsync("/api/auth/login", new { email = "a@example.com", password = "wrong" });

        var blockedOnFirst = await first.PostAsJsonAsync(
            "/api/auth/login", new { email = "b@example.com", password = "wrong" });
        var allowedOnSecond = await second.PostAsJsonAsync(
            "/api/auth/login", new { email = "c@example.com", password = "wrong" });

        Assert.That(blockedOnFirst.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(allowedOnSecond.StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests));
    }

    [Test]
    public async Task Given_RequestFromAnotherWebsite_When_LoginIsCalled_Then_ItIsForbidden()
    {
        await GivenRegisteredUserAsync();
        Browser.DefaultRequestHeaders.Add("Origin", "https://evil.example");

        var response = await LogInAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Given_RequestFromTheWebApp_When_LoginIsCalled_Then_ItSucceeds()
    {
        await GivenRegisteredUserAsync();
        Browser.DefaultRequestHeaders.Add("Origin", "https://localhost:5173");

        var response = await LogInAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private static async Task<string?> GetDetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>())?.Detail;
}
