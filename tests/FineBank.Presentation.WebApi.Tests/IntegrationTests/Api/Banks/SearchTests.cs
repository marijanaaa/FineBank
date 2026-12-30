using System.Net.Http.Json;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

[TestFixture]
public class SearchTests : BankTestBase
{
    [Test]
    public async Task Given_AQueryUnderTwoCharacters_When_Searched_Then_ReturnsNoResults()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()).Change("Coffee Shop"));

        var results = await GetAsync("/api/search?q=c");

        Assert.That(results.GetProperty("transactions").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Given_AMatchingDescriptionOrMerchant_When_Searched_Then_ReturnsTheTransaction()
    {
        await GivenLoggedInUserAsync();
        var login = Bank.LogIn(InstitutionId, FakeBank.Account()).Change("Coffee Shop").Change("Rent Payment");
        await GivenConnectedAsync(login);
        await WaitUntilAsync("/api/transactions", x => x.GetProperty("transactions").GetArrayLength() == 2);

        var results = await GetAsync("/api/search?q=coffee");

        var transactions = results.GetProperty("transactions").EnumerateArray().ToList();
        Assert.That(transactions, Has.Count.EqualTo(1));
        Assert.That(Text(transactions[0], "description"), Is.EqualTo("Coffee Shop"));
    }

    [Test]
    public async Task Given_AMatchingAccountNameOrBank_When_Searched_Then_ReturnsTheAccount()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account("My Savings")));

        var results = await GetAsync("/api/search?q=savings");

        var accounts = results.GetProperty("accounts").EnumerateArray().ToList();
        Assert.That(accounts, Has.Count.EqualTo(1));
        Assert.That(Text(accounts[0], "name"), Is.EqualTo("My Savings"));
    }

    [Test]
    public async Task Given_AMatchingBillName_When_Searched_Then_ReturnsTheBill()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()).RecurringOutflow("Netflix"));
        await WaitUntilAsync("/api/bills", x => x.GetArrayLength() == 1);

        var results = await GetAsync("/api/search?q=netf");

        var bills = results.GetProperty("bills").EnumerateArray().ToList();
        Assert.That(bills, Has.Count.EqualTo(1));
        Assert.That(Text(bills[0], "name"), Is.EqualTo("Netflix"));
    }

    [Test]
    public async Task Given_NoMatches_When_Searched_Then_ReturnsEmptyLists()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account()).Change("Coffee Shop"));

        var results = await GetAsync("/api/search?q=zzzzz");

        Assert.That(results.GetProperty("transactions").GetArrayLength(), Is.Zero);
        Assert.That(results.GetProperty("accounts").GetArrayLength(), Is.Zero);
        Assert.That(results.GetProperty("bills").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Given_AnotherUsersData_When_Searched_Then_ItIsNotIncluded()
    {
        await GivenLoggedInUserAsync();
        await GivenConnectedAsync(Bank.LogIn(InstitutionId, FakeBank.Account("Coffee Fund")));

        using var otherBrowser = Api.CreateBrowser();
        var otherEmail = $"other-{Guid.NewGuid():N}@example.com";
        await RegisterAsync(otherEmail);
        await otherBrowser.PostAsJsonAsync("/api/auth/login", new { email = otherEmail, password = Password });

        var results = await GetAsync("/api/search?q=coffee", otherBrowser);

        Assert.That(results.GetProperty("accounts").GetArrayLength(), Is.Zero);
    }
}
