using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FineBank.Domain.Models.Accounts;

using Npgsql;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class BankConnectionTests : BankTestBase
{
    [Test]
    public async Task Given_NewBank_When_Connected_Then_AccountsAndTotalAreShown()
    {
        await GivenLoggedInUserAsync();

        await GivenConnectedAsync(Bank.LogIn(
            InstitutionId, FakeBank.Account(balance: 100), FakeBank.Account("Card", AccountType.CreditCard, 30)));

        var result = await GetAsync("/api/accounts");
        Assert.That(result.GetProperty("totalBalance").GetDecimal(), Is.EqualTo(70));
        Assert.That(
            result.GetProperty("accounts").EnumerateArray().Select(x => Text(x, "type")),
            Is.EquivalentTo(new[] { "Checking", "CreditCard" }));
    }

    [Test]
    public async Task Given_ConnectedBank_When_StoredAndReturned_Then_TheAccessTokenIsNeverReadable()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account());

        var response = await ConnectAsync(login);

        Assert.That(response.ToString(), Does.Not.Contain(login.AccessToken));
        Assert.That((await GetAsync("/api/bank-connections")).ToString(), Does.Not.Contain(login.AccessToken));
        await using var database = NpgsqlDataSource.Create(TestDatabase.ConnectionString);
        await using var command = database.CreateCommand(
            "SELECT encrypted_access_token FROM bank_connections WHERE institution_id = $1");
        command.Parameters.AddWithValue(InstitutionId);
        Assert.That(await command.ExecuteScalarAsync(), Is.Not.Null.And.Not.Contain(login.AccessToken));
    }

    [Test]
    public async Task Given_ConnectedAccount_When_ConnectedAgain_Then_UserIsToldAndTheFirstConnectionStays()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()));
        var second = Bank.LogIn(InstitutionId, FakeBank.Account());

        var response = await ConnectAsync(second);

        Assert.That(response.GetProperty("addedAccounts").GetArrayLength(), Is.Zero);
        Assert.That(response.GetProperty("alreadyConnectedAccounts").GetArrayLength(), Is.EqualTo(1));
        Assert.That((await GetAsync("/api/bank-connections")).GetArrayLength(), Is.EqualTo(1));
        Assert.That(second.HasEnded, Is.True);
    }

    [Test]
    public async Task Given_ConnectedAccount_When_ConnectedAgainWithANewOne_Then_OnlyTheNewOneIsAdded()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()));

        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account(), FakeBank.Account("Savings")));

        Assert.That(
            (await GetAccountsAsync()).Select(x => Text(x, "name")), Is.EqualTo(new[] { "Checking", "Savings" }));
    }

    [Test]
    public async Task Given_UnknownPublicToken_When_Connecting_Then_ReturnsBadRequest()
    {
        await GivenLoggedInUserAsync();

        var response = await Browser.PostAsJsonAsync("/api/bank-connections", new { publicToken = "unknown" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Given_BankIsUnavailable_When_Connecting_Then_ReturnsBadGatewayAndSavesNothing()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account());
        login.IsUnavailable = true;

        var response = await Browser.PostAsJsonAsync("/api/bank-connections", new { publicToken = login.PublicToken });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadGateway));
        Assert.That((await GetAsync("/api/bank-connections")).GetArrayLength(), Is.Zero);
        Assert.That(login.HasEnded, Is.True);
    }

    [Test]
    public async Task Given_ExpiredAccess_When_Reconnected_Then_TheSameAccountsAndHistoryRemain()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account()).Change("old");
        await GivenConnectedAsync(login);
        var accountId = Text((await GetAccountsAsync())[0], "id");

        login.IsExpired = true;
        await SyncAsync();
        var expired = await WaitUntilAsync(
            "/api/bank-connections", x => Text(x[0], "status") == "ReconnectRequired");
        Assert.That(Descriptions(await GetAsync("/api/transactions")), Is.EqualTo(new[] { "old" }));

        var linkToken = await Browser.PostAsync(
            $"/api/bank-connections/{Text(expired[0], "id")}/link-token", null);
        Assert.That(await linkToken.Content.ReadAsStringAsync(), Does.Contain("link-renew"));

        login.IsExpired = false;
        login.Change("new", date: "2026-12-02");
        await SyncAsync();
        await WaitUntilAsync("/api/bank-connections", x => Text(x[0], "status") == "Ready");

        Assert.That(Descriptions(await GetAsync("/api/transactions")), Is.EqualTo(new[] { "new", "old" }));
        Assert.That(Text((await GetAccountsAsync()).Single(), "id"), Is.EqualTo(accountId));
    }

    [Test]
    public async Task Given_AnotherUser_When_TheConnectionIsUsed_Then_ReturnsNotFound()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()));
        var id = Text((await GetAsync("/api/bank-connections"))[0], "id");
        using var otherBrowser = await GivenOtherUserAsync();

        var sync = await otherBrowser.PostAsync($"/api/bank-connections/{id}/sync", null);
        var linkToken = await otherBrowser.PostAsync($"/api/bank-connections/{id}/link-token", null);

        Assert.That(sync.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(linkToken.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await GetAsync("/api/bank-connections", otherBrowser)).GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Given_SwaggerIsOff_When_TheDevelopmentEndpointIsCalled_Then_ItDoesNotExist()
    {
        await GivenLoggedInUserAsync();

        var response = await Browser.PostAsync("/api/dev/bank-connections", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Given_SwaggerIsOn_When_TheDevelopmentEndpointsAreCalled_Then_ConnectsAndExpiresATestBank()
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString, isSwaggerEnabled: true);
        using var browser = api.CreateBrowser();
        await GivenRegisteredUserAsync();
        await LogInAsync(browser: browser);

        var connected = await browser.PostAsync("/api/dev/bank-connections", null);

        var body = await connected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(Text(body.GetProperty("addedAccounts")[0], "type"), Is.EqualTo("Checking"));
        var id = Text(body.GetProperty("addedAccounts")[0], "bankConnectionId");
        var expired = await browser.PostAsync($"/api/dev/bank-connections/{id}/expire", null);
        Assert.That(expired.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await browser.GetStringAsync("/swagger/v1/swagger.json"), Does.Contain("/api/dev/bank-connections"));
    }

    private async Task<HttpClient> GivenOtherUserAsync()
    {
        var browser = Api.CreateBrowser();
        var email = $"other-{Guid.NewGuid():N}@example.com";
        (await RegisterAsync(email)).EnsureSuccessStatusCode();
        (await browser.PostAsJsonAsync("/api/auth/login", new { email, password = Password })).EnsureSuccessStatusCode();
        return browser;
    }
}
