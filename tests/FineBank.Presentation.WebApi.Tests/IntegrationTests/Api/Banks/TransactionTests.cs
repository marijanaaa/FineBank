using System.Net;

using FineBank.Domain.Models.Transactions;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class TransactionTests : BankTestBase
{
    [Test]
    public async Task Given_Transactions_When_Filtered_Then_TransfersAppearOnlyUnderAll()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account())
            .Change("salary", -1000, "2026-12-04", TransactionCategory.Income)
            .Change("food", 20, "2026-12-03")
            .Change("transfer in", -50, "2026-12-02", TransactionCategory.Transfer)
            .Change("card payment", 50, "2026-12-01", TransactionCategory.Transfer));

        var all = await GetAsync("/api/transactions");

        Assert.That(Descriptions(all), Is.EqualTo(new[] { "salary", "food", "transfer in", "card payment" }));
        Assert.That(Descriptions(await GetAsync("/api/transactions?type=revenue")), Is.EqualTo(new[] { "salary" }));
        Assert.That(Descriptions(await GetAsync("/api/transactions?type=expenses")), Is.EqualTo(new[] { "food" }));
        var salary = all.GetProperty("transactions")[0];
        Assert.That(Text(salary, "type"), Is.EqualTo("Credit"));
        Assert.That(salary.GetProperty("amount").GetDecimal(), Is.EqualTo(1000));
        Assert.That(Text(salary, "paymentMethod"), Is.EqualTo("Checking"));
        Assert.That(Text(salary, "receipt"), Has.Length.EqualTo(8));
    }

    [Test]
    public async Task Given_ManyTransactions_When_MoreAreLoaded_Then_EachAppearsOnceFromNewestToOldest()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account());
        for (var i = 0; i < 7; i++)
            login.Change($"t{i}", date: $"2026-12-0{1 + i / 3}");
        await GivenConnectedAsync(login);
        var path = $"/api/accounts/{Text((await GetAccountsAsync())[0], "id")}/transactions?limit=3";

        var seen = new List<(string? Date, string? Description)>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var page = await GetAsync($"{path}&cursor={cursor}");
            seen.AddRange(page.GetProperty("transactions").EnumerateArray()
                .Select(x => (Text(x, "date"), Text(x, "description"))));
            cursor = Text(page, "nextCursor");
            pages++;
        }
        while (cursor is not null && pages < 10);

        Assert.That(pages, Is.EqualTo(3));
        Assert.That(seen.Select(x => x.Description).Distinct().Count(), Is.EqualTo(7));
        Assert.That(seen, Has.Count.EqualTo(7));
        Assert.That(seen.Select(x => x.Date), Is.Ordered.Descending);
    }

    [Test]
    public async Task Given_BankChanges_When_Updated_Then_TransactionsAreReplacedChangedAndRemoved()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account())
            .Change("pending", 10, "2026-12-03", isPending: true)
            .Change("changed", 10, "2026-12-02")
            .Change("removed", 10, "2026-12-01");
        await GivenConnectedAsync(login);
        var before = await GetAsync("/api/transactions");
        Assert.That(Text(before.GetProperty("transactions")[0], "status"), Is.EqualTo("Pending"));

        login.Change("posted", 12, "2026-12-03", replacesPending: "pending")
            .Remove("pending")
            .Change("changed", 99, "2026-12-02")
            .Remove("removed");
        await SyncAsync();

        var after = await WaitUntilAsync("/api/transactions", x => Descriptions(x).Contains("posted"));
        Assert.That(Descriptions(after), Is.EqualTo(new[] { "posted", "changed" }));
        var posted = after.GetProperty("transactions")[0];
        Assert.That(Text(posted, "status"), Is.EqualTo("Complete"));
        Assert.That(Text(posted, "receipt"), Is.EqualTo(Text(before.GetProperty("transactions")[0], "receipt")));
        Assert.That(after.GetProperty("transactions")[1].GetProperty("amount").GetDecimal(), Is.EqualTo(99));
    }

    [Test]
    public async Task Given_BankIsUnavailable_When_Updated_Then_OldDataAndUpdateTimeStay()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account()).Change("t1");
        await GivenConnectedAsync(login);
        var updatedAt = Text((await GetAsync("/api/bank-connections"))[0], "lastUpdatedAt");

        login.IsUnavailable = true;
        await SyncAsync();
        var failed = await WaitUntilAsync(
            "/api/bank-connections", x => x[0].GetProperty("hasLastUpdateFailed").GetBoolean());

        Assert.That(Text(failed[0], "lastUpdatedAt"), Is.EqualTo(updatedAt));
        Assert.That(Text(failed[0], "status"), Is.EqualTo("Ready"));
        Assert.That(Descriptions(await GetAsync("/api/transactions")), Is.EqualTo(new[] { "t1" }));
    }

    [Test]
    public async Task Given_FailedUpdate_When_UserLogsInAgain_Then_TheUpdateIsRepeated()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account()).Change("t1");
        await GivenConnectedAsync(login);
        login.IsUnavailable = true;
        await SyncAsync();
        await WaitUntilAsync("/api/bank-connections", x => x[0].GetProperty("hasLastUpdateFailed").GetBoolean());

        login.IsUnavailable = false;
        login.Change("t2", date: "2026-12-02");
        await LogInAsync();

        await WaitUntilAsync("/api/transactions", x => Descriptions(x).Count == 2);
    }

    [TestCase(5, 1)]
    [TestCase(7, 2)]
    public async Task Given_ConnectedBank_When_UserLogsInHoursLater_Then_OnlyDataOlderThan6HoursIsUpdated(
        int hours, int expectedCount)
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString);
        using var browser = api.CreateBrowser();
        await GivenRegisteredUserAsync();
        await LogInAsync(browser: browser);
        var login = api.Bank.LogIn(InstitutionId, FakeBank.Account()).Change("t1");
        await GivenConnectedAsync(login, browser);

        login.Change("t2");
        api.Clock.Advance(TimeSpan.FromHours(hours));
        await LogInAsync(browser: browser);

        if (expectedCount == 1)
            await Task.Delay(500);
        await WaitUntilAsync("/api/transactions", x => Descriptions(x).Count == expectedCount, browser);
    }

    [TestCase("limit=0")]
    [TestCase("limit=101")]
    [TestCase("cursor=wrong")]
    [TestCase("type=unknown")]
    public async Task Given_InvalidQuery_When_TransactionsAreRequested_Then_ReturnsBadRequest(string query)
    {
        await GivenLoggedInUserAsync();

        var response = await Browser.GetAsync($"/api/transactions?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
