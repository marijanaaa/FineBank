using System.Net;

using FineBank.Domain.Models.Accounts;

using Npgsql;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class LostBankAccessTests : BankTestBase
{
    [Test]
    public async Task Given_UnreadableAccessToken_When_Updated_Then_AsksToConnectAgainAndKeepsTheData()
    {
        await GivenConnectionWithLostAccessAsync();
        var id = Text((await GetAsync("/api/bank-connections"))[0], "id");

        var linkToken = await Browser.PostAsync($"/api/bank-connections/{id}/link-token", null);

        Assert.That(linkToken.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await linkToken.Content.ReadAsStringAsync(), Does.Contain("connect the bank again"));
        Assert.That(Descriptions(await GetAsync("/api/transactions")), Is.EqualTo(new[] { "old" }));
    }

    [Test]
    public async Task Given_UnreadableAccessToken_When_AllAccountsAreRemoved_Then_TheBankCanBeConnectedAgain()
    {
        await GivenConnectionWithLostAccessAsync();

        foreach (var account in await GetAccountsAsync())
            await RemoveAsync(Text(account, "id"));

        Assert.That((await GetAsync("/api/bank-connections")).GetArrayLength(), Is.Zero);
        await GivenConnectedAsync(LogInAgain());
        Assert.That(await GetAccountsAsync(), Has.Count.EqualTo(2));
        Assert.That(Descriptions(await GetAsync("/api/transactions")), Is.EqualTo(new[] { "new" }));
    }

    [Test]
    public async Task Given_UnreadableAccessToken_When_OneAccountIsRemovedAndConnectedAgain_Then_ItUsesTheNewConnection()
    {
        await GivenConnectionWithLostAccessAsync();
        await RemoveAsync(Text((await GetAccountsAsync()).Single(x => Text(x, "name") == "Checking"), "id"));

        var response = await ConnectAsync(LogInAgain());

        Assert.That(Text(response.GetProperty("addedAccounts")[0], "name"), Is.EqualTo("Checking"));
        Assert.That(Text(response.GetProperty("alreadyConnectedAccounts")[0], "name"), Is.EqualTo("Savings"));
        await WaitUntilAsync("/api/transactions", x => Descriptions(x).Contains("new"));
        Assert.That(await GetAccountsAsync(), Has.Count.EqualTo(2));
    }

    private FakeBank.Login LogInAgain() =>
        Bank.LogIn(InstitutionId, FakeBank.Account(), FakeBank.Account("Savings", AccountType.Savings)).Change("new");

    private async Task GivenConnectionWithLostAccessAsync()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(
            Bank.LogIn(InstitutionId, FakeBank.Account(), FakeBank.Account("Savings", AccountType.Savings)).Change("old"));

        await using var database = NpgsqlDataSource.Create(TestDatabase.ConnectionString);
        await using var command = database.CreateCommand(
            "UPDATE bank_connections SET encrypted_access_token = 'unreadable' WHERE institution_id = $1");
        command.Parameters.AddWithValue(InstitutionId);
        await command.ExecuteNonQueryAsync();

        await SyncAsync();
        await WaitUntilAsync("/api/bank-connections", x => Text(x[0], "status") == "ConnectAgainRequired");
    }

    private async Task RemoveAsync(string? accountId) =>
        Assert.That(
            (await Browser.DeleteAsync($"/api/accounts/{accountId}")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
}
