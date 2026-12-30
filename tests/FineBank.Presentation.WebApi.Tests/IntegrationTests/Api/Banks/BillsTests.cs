using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FineBank.Domain.Models.Bills;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class BillsTests : BankTestBase
{
    [Test]
    public async Task Given_RecurringOutflows_When_BillsAreRequested_Then_TheyComeBackOrderedByDueDate()
    {
        await GivenLoggedInUserAsync();
        var checking = FakeBank.Account("Checking");
        var login = Bank.LogIn(InstitutionId, checking)
            .RecurringOutflow("Netflix", amount: 15.99m, nextDueDate: "2027-02-01", account: checking)
            .RecurringOutflow(
                "Rent", amount: 1200, nextDueDate: "2027-01-05", lastChargeDate: "2026-12-05", account: checking);
        await GivenConnectedAsync(login);

        var bills = (await WaitUntilAsync("/api/bills", x => x.GetArrayLength() == 2)).EnumerateArray().ToList();

        Assert.That(bills.Select(x => Text(x, "name")), Is.EqualTo(new[] { "Rent", "Netflix" }));
        var rent = bills[0];
        Assert.That(Text(rent, "frequency"), Is.EqualTo("Monthly"));
        Assert.That(rent.GetProperty("amount").GetDecimal(), Is.EqualTo(1200));
        Assert.That(Text(rent, "nextDueDate"), Is.EqualTo("2027-01-05"));
        Assert.That(Text(rent, "lastChargeDate"), Is.EqualTo("2026-12-05"));
        Assert.That(rent.GetProperty("logoUrl").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(Text(rent, "bankName"), Is.EqualTo("Test Bank"));
        Assert.That(Text(rent, "accountName"), Is.EqualTo("Checking"));
        Assert.That(Text(rent, "accountLastDigits"), Is.EqualTo("1000"));
    }

    [Test]
    public async Task Given_ARecurringStreamsLatestTransactionHasALogo_When_BillsAreRequested_Then_ShowsThatLogo()
    {
        await GivenLoggedInUserAsync();
        var checking = FakeBank.Account("Checking");
        var login = Bank.LogIn(InstitutionId, checking)
            .Change("netflix-charge", logoUrl: "https://logo.example/netflix.png", account: checking)
            .RecurringOutflow("Netflix", account: checking, transactionId: "netflix-charge");
        await GivenConnectedAsync(login);

        var bills = await WaitUntilAsync("/api/bills", x => x.GetArrayLength() == 1);

        Assert.That(Text(bills[0], "logoUrl"), Is.EqualTo("https://logo.example/netflix.png"));
    }

    [Test]
    public async Task Given_NoRecurringOutflows_When_BillsAreRequested_Then_ReturnsAnEmptyList()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()));

        var bills = await GetAsync("/api/bills");

        Assert.That(bills.GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Given_ABillIsUpdated_When_BankDataIsSynced_Then_ItIsChangedNotDuplicated()
    {
        await GivenLoggedInUserAsync();
        var checking = FakeBank.Account("Checking");
        var login = Bank.LogIn(InstitutionId, checking).RecurringOutflow("Netflix", amount: 15.99m, account: checking);
        await GivenConnectedAsync(login);
        await WaitUntilAsync("/api/bills", x => x.GetArrayLength() == 1);

        login.RecurringOutflow("Netflix", amount: 17.99m, account: checking);
        await SyncAsync();

        var bills = await WaitUntilAsync(
            "/api/bills", x => x.EnumerateArray().Any(b => b.GetProperty("amount").GetDecimal() == 17.99m));
        Assert.That(bills.GetArrayLength(), Is.EqualTo(1));
    }

    [Test]
    public async Task Given_TheAccountThatPaysABill_When_Removed_Then_TheBillDisappears()
    {
        await GivenLoggedInUserAsync();
        var checking = FakeBank.Account("Checking");
        var savings = FakeBank.Account("Savings");
        var login = Bank.LogIn(InstitutionId, checking, savings)
            .Change("t1", account: checking)
            .RecurringOutflow("Netflix", account: savings);
        await GivenConnectedAsync(login);
        await WaitUntilAsync("/api/bills", x => x.GetArrayLength() == 1);

        var accountId = Text((await GetAccountsAsync()).Single(x => Text(x, "name") == "Savings"), "id");
        await Browser.DeleteAsync($"/api/accounts/{accountId}");

        var bills = await GetAsync("/api/bills");
        Assert.That(bills.GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Given_AnotherUsersBills_When_BillsAreRequested_Then_TheyAreNotIncluded()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()).RecurringOutflow("Netflix"));

        using var otherBrowser = Api.CreateBrowser();
        var otherEmail = $"other-{Guid.NewGuid():N}@example.com";
        await RegisterAsync(otherEmail);
        await otherBrowser.PostAsJsonAsync("/api/auth/login", new { email = otherEmail, password = Password });

        var bills = await GetAsync("/api/bills", otherBrowser);

        Assert.That(bills.GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Given_NoLogin_When_BillsAreRequested_Then_ReturnsUnauthorized()
    {
        var response = await Browser.GetAsync("/api/bills");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}
