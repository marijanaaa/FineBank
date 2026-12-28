using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Auth;

[TestFixture]
public class RegisterTests : ApiTestBase
{
    [Test]
    public async Task Given_ValidDetails_When_RegisterIsCalled_Then_TheUserCanLogIn()
    {
        var response = await RegisterAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That((await LogInAsync()).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_RegisteredEmail_When_RegisterIsCalledWithOtherCasing_Then_ReturnsConflict()
    {
        await GivenRegisteredUserAsync();

        var response = await RegisterAsync(Email.ToUpperInvariant());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("already registered"));
    }

    [Test]
    public async Task Given_SameEmail_When_RegisteredSeveralTimesAtOnce_Then_OnlyOneAccountIsCreated()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => RegisterAsync()));

        var statusCodes = responses.Select(x => x.StatusCode).ToList();
        Assert.That(statusCodes.Count(x => x == HttpStatusCode.Created), Is.EqualTo(1));
        Assert.That(statusCodes.Count(x => x == HttpStatusCode.Conflict), Is.EqualTo(5));
    }

    [Test]
    public async Task Given_InvalidFields_When_RegisterIsCalled_Then_ReturnsAnErrorForEachField()
    {
        var response = await Browser.PostAsJsonAsync("/api/auth/register", new { email = "no-at-sign", password = "short" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.That(
            errors.EnumerateObject().Select(x => x.Name),
            Is.EquivalentTo(new[] { "fullName", "email", "password" }));
    }

    [Test]
    public async Task Given_RequestLimitReached_When_RegisterIsCalled_Then_ReturnsTooManyRequests()
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString, accountRequestsPerHour: 1);
        using var browser = api.CreateBrowser();
        var request = new { fullName = "Ana Smith", email = Email, password = Password };
        await browser.PostAsJsonAsync("/api/auth/register", request);

        var response = await browser.PostAsJsonAsync("/api/auth/register", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
    }
}
