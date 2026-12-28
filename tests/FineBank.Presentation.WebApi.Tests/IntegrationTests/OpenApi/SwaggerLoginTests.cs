using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using FineBank.Presentation.WebApi.Tests.IntegrationTests.Api;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.OpenApi;

[TestFixture]
public class SwaggerLoginTests : ApiTestBase
{
    private ApiFactory _api = null!;
    private HttpClient _swagger = null!;

    [OneTimeSetUp]
    public void StartApi() => _api = new ApiFactory(TestDatabase.ConnectionString, isSwaggerEnabled: true);

    [OneTimeTearDown]
    public async Task StopApi() => await _api.DisposeAsync();

    [SetUp]
    public void OpenSwagger() => _swagger = _api.CreateBrowser();

    [TearDown]
    public void CloseSwagger() => _swagger.Dispose();

    [Test]
    public async Task Given_TokenFromSwagger_When_AProtectedEndpointIsCalled_Then_ItSucceeds()
    {
        await GivenRegisteredUserAsync();
        await GivenTokenAsync();

        var response = await GetMeAsync(_swagger);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain(Email));
    }

    [Test]
    public async Task Given_TokenFromSwagger_When_TheUserLogsOut_Then_TheTokenStopsWorking()
    {
        await GivenRegisteredUserAsync();
        await GivenTokenAsync();

        await _swagger.PostAsync("/api/auth/logout", null);

        Assert.That((await GetMeAsync(_swagger)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Given_WrongPassword_When_ATokenIsRequested_Then_ReturnsUnauthorized()
    {
        await GivenRegisteredUserAsync();

        var response = await RequestTokenAsync(_swagger, "wrong-password");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Given_SwaggerTurnedOff_When_ATokenIsUsedOrRequested_Then_ItIsRefused()
    {
        await GivenRegisteredUserAsync();
        await GivenTokenAsync();
        Browser.DefaultRequestHeaders.Authorization = _swagger.DefaultRequestHeaders.Authorization;

        var useToken = await GetMeAsync(Browser);
        var requestToken = await RequestTokenAsync(Browser, Password);

        Assert.That(useToken.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(requestToken.IsSuccessStatusCode, Is.False);
    }

    [Test]
    public async Task Given_SwaggerTurnedOn_When_TheDocumentIsRequested_Then_ItDescribesTheLogin()
    {
        var document = await _swagger.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("FineBank login");
        Assert.That(
            scheme.GetProperty("flows").GetProperty("password").GetProperty("tokenUrl").GetString(),
            Is.EqualTo("/api/auth/token"));
        Assert.That(document.GetProperty("security")[0].TryGetProperty("FineBank login", out _), Is.True);
    }

    private async Task GivenTokenAsync()
    {
        var response = await RequestTokenAsync(_swagger, Password);
        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        _swagger.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private Task<HttpResponseMessage> RequestTokenAsync(HttpClient client, string password) =>
        client.PostAsync("/api/auth/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = Email,
            ["password"] = password
        }));
}
