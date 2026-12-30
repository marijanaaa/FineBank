using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FineBank.Domain.Models.Transactions;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class ExpenseTests : BankTestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(Api.Clock.GetUtcNow().UtcDateTime);

    [Test]
    public async Task Given_Transactions_When_ExpensesAreRequested_Then_OnlySpendingIsCounted()
    {
        var today = Today;
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account())
            .Change("groceries", 20.25m, Iso(today))
            .Change("rent", 700, Iso(today), TransactionCategory.Housing)
            .Change("salary", -1000, Iso(today), TransactionCategory.Income)
            .Change("refund", -5, Iso(today))
            .Change("card payment", 50, Iso(today), TransactionCategory.Transfer));

        var categories = (await GetAsync($"/api/expenses/categories?today={Iso(today)}")).EnumerateArray().ToList();
        var weekly = await GetAsync($"/api/expenses/comparison?period=weekly&today={Iso(today)}");
        var monthly = await GetAsync($"/api/expenses/comparison?today={Iso(today)}");

        Assert.That(categories, Has.Count.EqualTo(6));
        Assert.That(categories.Sum(x => Amount(x, "amount")), Is.EqualTo(720.25m));
        var food = categories.Single(x => Text(x, "category") == "Food");
        Assert.That(Amount(food, "amount"), Is.EqualTo(20.25m));
        Assert.That(
            food.GetProperty("latestTransactions").EnumerateArray().Select(x => Text(x, "description")),
            Is.EqualTo(new[] { "groceries" }));
        Assert.That(Amount(PointOf(weekly, today), "currentAmount"), Is.EqualTo(720.25m));
        Assert.That(Text(monthly, "period"), Is.EqualTo("Monthly"));
        Assert.That(
            Amount(PointOf(monthly, new DateOnly(today.Year, today.Month, 1)), "currentAmount"), Is.EqualTo(720.25m));
    }

    [Test]
    public async Task Given_ExpensesOfAnotherUser_When_ExpensesAreRequested_Then_TheyAreNotIncluded()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()).Change("groceries", 20, Iso(Today)));

        using var otherBrowser = Api.CreateBrowser();
        await RegisterAsync($"other-{Email}");
        await otherBrowser.PostAsync(
            "/api/auth/login",
            JsonContent.Create(new { email = $"other-{Email}", password = Password }));

        var categories = await GetAsync("/api/expenses/categories", otherBrowser);
        var comparison = await GetAsync("/api/expenses/comparison", otherBrowser);

        Assert.That(categories.EnumerateArray().Sum(x => Amount(x, "amount")), Is.Zero);
        Assert.That(
            comparison.GetProperty("points").EnumerateArray()
                .All(x => x.GetProperty("currentAmount").ValueKind == JsonValueKind.Null),
            Is.True);
    }

    [TestCase("comparison?period=daily")]
    [TestCase("comparison?today=2020-01-01")]
    [TestCase("categories?today=2020-01-01")]
    [TestCase("categories?today=wrong")]
    public async Task Given_InvalidQuery_When_ExpensesAreRequested_Then_ReturnsBadRequest(string path)
    {
        await GivenLoggedInUserAsync();

        var response = await Browser.GetAsync($"/api/expenses/{path}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("comparison")]
    [TestCase("categories")]
    public async Task Given_NoLogin_When_ExpensesAreRequested_Then_ReturnsUnauthorized(string path)
    {
        var response = await Browser.GetAsync($"/api/expenses/{path}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd");

    private static decimal Amount(JsonElement element, string property) => element.GetProperty(property).GetDecimal();

    private static JsonElement PointOf(JsonElement comparison, DateOnly startDate) =>
        comparison.GetProperty("points").EnumerateArray().Single(x => Text(x, "startDate") == Iso(startDate));
}
