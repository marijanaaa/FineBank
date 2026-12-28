using System.Net;
using System.Net.Http.Json;

using FineBank.Domain.Models.Accounts;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class AccountTests : BankTestBase
{
    [Test]
    public async Task Given_BranchName_When_BankDataIsUpdated_Then_TheBranchNameStays()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account(balance: 100));
        await GivenConnectedAsync(login);
        var path = $"/api/accounts/{Text((await GetAccountsAsync())[0], "id")}";

        var change = await Browser.PatchAsJsonAsync(path, new { branchName = " Main Street " });
        login.Accounts = [login.Accounts[0] with { Balance = 250 }];
        await SyncAsync();

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var account = await WaitUntilAsync(path, x => x.GetProperty("balance").GetDecimal() == 250);
        Assert.That(Text(account, "branchName"), Is.EqualTo("Main Street"));
    }

    [Test]
    public async Task Given_TooLongBranchName_When_Changed_Then_ReturnsBadRequest()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()));

        var response = await Browser.PatchAsJsonAsync(
            $"/api/accounts/{Text((await GetAccountsAsync())[0], "id")}",
            new { branchName = new string('x', Account.BranchNameMaximumLength + 1) });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Given_TwoAccounts_When_OneIsRemoved_Then_ItDisappearsAndStaysAwayAfterAnUpdate()
    {
        await GivenLoggedInUserAsync();
        var savings = FakeBank.Account("Savings", AccountType.Savings, 500);
        var login = Bank.LogIn(InstitutionId, FakeBank.Account(), savings)
            .Change("kept")
            .Change("deleted", account: savings);
        await GivenConnectedAsync(login);

        await RemoveAccountAsync("Savings");
        login.Change("later", account: savings).Change("marker", date: "2026-12-02");
        await SyncAsync();
        var page = await WaitUntilAsync("/api/transactions", x => Descriptions(x).Contains("marker"));

        Assert.That(Descriptions(page), Is.EqualTo(new[] { "marker", "kept" }));
        var accounts = await GetAsync("/api/accounts");
        Assert.That(accounts.GetProperty("accounts").GetArrayLength(), Is.EqualTo(1));
        Assert.That(accounts.GetProperty("totalBalance").GetDecimal(), Is.EqualTo(100));
        Assert.That(login.HasEnded, Is.False);
    }

    [Test]
    public async Task Given_RemovedAccount_When_AddedAgain_Then_ItsHistoryIsShownAgain()
    {
        await GivenLoggedInUserAsync();
        var savings = FakeBank.Account("Savings", AccountType.Savings, 500);
        await GivenConnectedAsync(
            Bank.LogIn(InstitutionId, FakeBank.Account(), savings).Change("kept").Change("restored", account: savings));
        await RemoveAccountAsync("Savings");

        var response = await ConnectAsync(
            Bank.LogIn(InstitutionId, FakeBank.Account(), FakeBank.Account("Savings", AccountType.Savings, 600)));

        Assert.That(Text(response.GetProperty("addedAccounts")[0], "name"), Is.EqualTo("Savings"));
        var page = await WaitUntilAsync("/api/transactions", x => Descriptions(x).Count == 2);
        Assert.That(Descriptions(page), Is.EquivalentTo(new[] { "kept", "restored" }));
        Assert.That((await GetAsync("/api/bank-connections")).GetArrayLength(), Is.EqualTo(1));
    }

    [Test]
    public async Task Given_LastAccountOfABank_When_Removed_Then_TheBankConnectionEnds()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account()).Change("t1");
        await GivenConnectedAsync(login);

        await RemoveAccountAsync("Checking");

        Assert.That(login.HasEnded, Is.True);
        Assert.That((await GetAsync("/api/bank-connections")).GetArrayLength(), Is.Zero);
        Assert.That(Descriptions(await GetAsync("/api/transactions")), Is.Empty);
    }

    [Test]
    public async Task Given_AnotherUsersAccount_When_Used_Then_ReturnsNotFound()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()));
        var path = $"/api/accounts/{Text((await GetAccountsAsync())[0], "id")}";
        using var otherBrowser = Api.CreateBrowser();
        var email = $"other-{Guid.NewGuid():N}@example.com";
        await RegisterAsync(email);
        await otherBrowser.PostAsJsonAsync("/api/auth/login", new { email, password = Password });

        HttpResponseMessage[] responses =
        [
            await otherBrowser.GetAsync(path),
            await otherBrowser.GetAsync($"{path}/transactions"),
            await otherBrowser.PatchAsJsonAsync(path, new { branchName = "x" }),
            await otherBrowser.DeleteAsync(path)
        ];

        Assert.That(responses.Select(x => x.StatusCode), Is.All.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await GetAccountsAsync(), Has.Count.EqualTo(1));
    }

    private async Task RemoveAccountAsync(string name)
    {
        var account = (await GetAccountsAsync()).Single(x => Text(x, "name") == name);
        var response = await Browser.DeleteAsync($"/api/accounts/{Text(account, "id")}");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }
}
