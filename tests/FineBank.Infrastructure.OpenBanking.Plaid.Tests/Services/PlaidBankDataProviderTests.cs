using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Transactions;
using FineBank.Infrastructure.OpenBanking.Plaid.Services;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Tests.Services;

[TestFixture]
[TestOf(typeof(PlaidBankDataProvider))]
public class PlaidBankDataProviderTests
{
    private StubPlaid _plaid = null!;
    private PlaidBankDataProvider _provider = null!;

    [SetUp]
    public void SetUp()
    {
        _plaid = new StubPlaid();
        _provider = _plaid.CreateProvider();
    }

    [TearDown]
    public void TearDown() => _plaid.Dispose();

    [Test]
    public async Task Given_NewConnection_When_LinkTokenIsCreated_Then_Requests730DaysOfTransactions()
    {
        _plaid.Returns("""{ "link_token": "link", "expiration": "2026-12-30T10:00:00Z" }""");

        var token = await _provider.CreateLinkTokenAsync(Guid.NewGuid(), null, CancellationToken.None);

        Assert.That(token.Value, Is.EqualTo("link"));
        Assert.That(_plaid.Requests[0].Body, Does.Contain("\"products\":[\"transactions\"]"));
        Assert.That(_plaid.Requests[0].Body, Does.Contain("\"days_requested\":730"));
        Assert.That(_plaid.Requests[0].Body, Does.Not.Contain("access_token"));
    }

    [Test]
    public async Task Given_ExistingConnection_When_LinkTokenIsCreated_Then_SendsNoProducts()
    {
        _plaid.Returns("""{ "link_token": "link", "expiration": "2026-12-30T10:00:00Z" }""");

        await _provider.CreateLinkTokenAsync(Guid.NewGuid(), "access", CancellationToken.None);

        Assert.That(_plaid.Requests[0].Body, Does.Contain("\"access_token\":\"access\""));
        Assert.That(_plaid.Requests[0].Body, Does.Not.Contain("products"));
    }

    [Test]
    public async Task Given_SeveralPages_When_ChangesAreRead_Then_ReturnsAllOfThemWithTheLastCursor()
    {
        _plaid
            .Returns(Page("c1", hasMore: true, added: Transaction("t1")))
            .Returns(Page("c2", hasMore: false, added: Transaction("t2"), removed: """{ "transaction_id": "t0" }"""));

        var changes = await _provider.GetTransactionChangesAsync("access", "c0", CancellationToken.None);

        Assert.That(changes.AddedOrModified.Select(x => x.Details.ProviderTransactionId), Is.EqualTo(new[] { "t1", "t2" }));
        Assert.That(changes.RemovedIds, Is.EqualTo(new[] { "t0" }));
        Assert.That(changes.Cursor, Is.EqualTo("c2"));
        Assert.That(changes.History, Is.EqualTo(BankHistoryStatus.Complete));
        Assert.That(_plaid.Requests[1].Body, Does.Contain("\"cursor\":\"c1\""));
    }

    [Test]
    public async Task Given_DataChangesWhileReading_When_ChangesAreRead_Then_StartsAgainFromTheFirstPage()
    {
        _plaid
            .Returns(Page("c1", hasMore: true, added: Transaction("t1")))
            .Fails("TRANSACTIONS_SYNC_MUTATION_DURING_PAGINATION")
            .Returns(Page("c9", hasMore: false, added: Transaction("t1")));

        var changes = await _provider.GetTransactionChangesAsync("access", "c0", CancellationToken.None);

        Assert.That(_plaid.Requests[2].Body, Does.Contain("\"cursor\":\"c0\""));
        Assert.That(changes.AddedOrModified, Has.Count.EqualTo(1));
        Assert.That(changes.Cursor, Is.EqualTo("c9"));
    }

    [Test]
    public async Task Given_BankIsStillPreparing_When_ChangesAreRead_Then_ReturnsNoCursor()
    {
        _plaid.Returns(Page("", hasMore: false, status: "NOT_READY"));

        var changes = await _provider.GetTransactionChangesAsync("access", null, CancellationToken.None);

        Assert.That(changes.Cursor, Is.Null);
        Assert.That(changes.History, Is.EqualTo(BankHistoryStatus.NotReady));
        Assert.That(_plaid.Requests[0].Body, Does.Not.Contain("cursor"));
    }

    [TestCase("RENT_AND_UTILITIES", "RENT_AND_UTILITIES_RENT", 10, TransactionCategory.Housing)]
    [TestCase("HOME_IMPROVEMENT", "HOME_IMPROVEMENT_FURNITURE", 10, TransactionCategory.Housing)]
    [TestCase("LOAN_PAYMENTS", "LOAN_PAYMENTS_MORTGAGE_PAYMENT", 10, TransactionCategory.Housing)]
    [TestCase("LOAN_PAYMENTS", "LOAN_PAYMENTS_MORTGAGE_PAYMENT", -10, TransactionCategory.Transfer)]
    [TestCase("FOOD_AND_DRINK", "FOOD_AND_DRINK_COFFEE", 10, TransactionCategory.Food)]
    [TestCase("TRANSPORTATION", "TRANSPORTATION_GAS", 10, TransactionCategory.Transportation)]
    [TestCase("TRAVEL", "TRAVEL_FLIGHTS", 10, TransactionCategory.Transportation)]
    [TestCase("ENTERTAINMENT", "ENTERTAINMENT_MUSIC_AND_AUDIO", 10, TransactionCategory.Entertainment)]
    [TestCase("GENERAL_MERCHANDISE", "GENERAL_MERCHANDISE_OTHER", 10, TransactionCategory.Shopping)]
    [TestCase("PERSONAL_CARE", "PERSONAL_CARE_GYMS", 10, TransactionCategory.Shopping)]
    [TestCase("MEDICAL", "MEDICAL_DENTAL_CARE", 10, TransactionCategory.Others)]
    [TestCase("LOAN_PAYMENTS", "LOAN_PAYMENTS_CAR_PAYMENT", 10, TransactionCategory.Others)]
    [TestCase("INCOME", "INCOME_WAGES", -10, TransactionCategory.Income)]
    [TestCase("INCOME", "INCOME_WAGES", 10, TransactionCategory.Others)]
    [TestCase("LOAN_PAYMENTS", "LOAN_PAYMENTS_CREDIT_CARD_PAYMENT", 10, TransactionCategory.Transfer)]
    [TestCase("TRANSFER_OUT", "TRANSFER_OUT_SAVINGS", 10, TransactionCategory.Transfer)]
    [TestCase("TRANSFER_IN", "TRANSFER_IN_DEPOSIT", -10, TransactionCategory.Transfer)]
    public async Task Given_PlaidCategory_When_ChangesAreRead_Then_AssignsOneFineBankCategory(
        string primary, string detailed, decimal amount, TransactionCategory expected)
    {
        var category = $$"""{ "primary": "{{primary}}", "detailed": "{{detailed}}" }""";
        _plaid.Returns(Page("c1", hasMore: false, added: Transaction("t1", amount, category)));

        var changes = await _provider.GetTransactionChangesAsync("access", null, CancellationToken.None);

        Assert.That(changes.AddedOrModified.Single().Details.Category, Is.EqualTo(expected));
    }

    [TestCase("depository", "checking", AccountType.Checking)]
    [TestCase("depository", "savings", AccountType.Savings)]
    [TestCase("credit", "credit card", AccountType.CreditCard)]
    [TestCase("loan", "mortgage", AccountType.Loan)]
    [TestCase("investment", "401k", AccountType.Investment)]
    public async Task Given_PlaidAccount_When_AccountsAreRead_Then_AssignsTheAccountType(
        string type, string subtype, AccountType expected)
    {
        _plaid.Returns($$"""{ "accounts": [{{Account(type, subtype)}}] }""");

        var accounts = await _provider.GetAccountsAsync("access", CancellationToken.None);

        Assert.That(accounts.Single(), Is.EqualTo(new BankAccount("a1", "Account", "1000", expected, 12.5m, "USD")));
    }

    [Test]
    public async Task Given_UnsupportedAccountType_When_AccountsAreRead_Then_LeavesItOut()
    {
        _plaid.Returns($$"""{ "accounts": [{{Account("other", "other")}}] }""");

        Assert.That(await _provider.GetAccountsAsync("access", CancellationToken.None), Is.Empty);
    }

    [TestCase("ITEM_LOGIN_REQUIRED", typeof(BankReconnectRequiredException))]
    [TestCase("INVALID_PUBLIC_TOKEN", typeof(InvalidBankLoginException))]
    [TestCase("INTERNAL_SERVER_ERROR", typeof(BankDataUnavailableException))]
    public void Given_PlaidError_When_Called_Then_ThrowsTheMatchingException(string errorCode, Type expected)
    {
        _plaid.Fails(errorCode);

        Task Act() => _provider.GetAccountsAsync("access", CancellationToken.None);

        Assert.ThrowsAsync(expected, Act);
    }

    [Test]
    public void Given_AccessHasAlreadyEnded_When_ItIsEndedAgain_Then_DoesNotFail()
    {
        _plaid.Fails("ITEM_NOT_FOUND");

        Task Act() => _provider.EndAccessAsync("access", CancellationToken.None);

        Assert.DoesNotThrowAsync(Act);
    }

    [Test]
    public async Task Given_RecurringStreams_When_OutflowsAreRead_Then_MapsTheLatestTransactionAndLastCharge()
    {
        _plaid.Returns(Recurring(Stream("s1", lastDate: "2026-12-01", transactionIds: ["t1", "t2"])));

        var outflows = await _provider.GetRecurringOutflowsAsync("access", CancellationToken.None);

        var outflow = outflows.Single();
        Assert.That(outflow.ProviderStreamId, Is.EqualTo("s1"));
        Assert.That(outflow.NextDueDate, Is.EqualTo(new DateOnly(2027, 1, 1)));
        Assert.That(outflow.LastChargeDate, Is.EqualTo(new DateOnly(2026, 12, 1)));
        Assert.That(outflow.LatestProviderTransactionId, Is.EqualTo("t2"));
    }

    [Test]
    public async Task Given_AnInactiveStream_When_OutflowsAreRead_Then_ItIsExcluded()
    {
        _plaid.Returns(Recurring(Stream("s1", isActive: false)));

        var outflows = await _provider.GetRecurringOutflowsAsync("access", CancellationToken.None);

        Assert.That(outflows, Is.Empty);
    }

    [Test]
    public async Task Given_AStreamWithNoPredictedNextDate_When_OutflowsAreRead_Then_ItIsExcluded()
    {
        _plaid.Returns(Recurring(Stream("s1", predictedNextDate: "null")));

        var outflows = await _provider.GetRecurringOutflowsAsync("access", CancellationToken.None);

        Assert.That(outflows, Is.Empty);
    }

    private static string Stream(
        string id,
        string predictedNextDate = "\"2027-01-01\"",
        string lastDate = "2026-12-01",
        string[]? transactionIds = null,
        bool isActive = true) =>
        $$"""
        {
            "stream_id": "{{id}}", "account_id": "a1", "description": "NETFLIX", "merchant_name": "Netflix",
            "frequency": "MONTHLY", "last_amount": { "amount": 15.99 }, "predicted_next_date": {{predictedNextDate}},
            "last_date": "{{lastDate}}", "transaction_ids": [{{string.Join(",", (transactionIds ?? ["t1"]).Select(x => $"\"{x}\""))}}],
            "is_active": {{(isActive ? "true" : "false")}}
        }
        """;

    private static string Recurring(string outflowStream) => $$"""{ "outflow_streams": [{{outflowStream}}], "inflow_streams": [] }""";

    private static string Account(string type, string subtype) =>
        $$"""
        {
            "account_id": "a1", "name": "Account", "mask": "1000", "type": "{{type}}", "subtype": "{{subtype}}",
            "balances": { "available": 1, "current": 12.5, "iso_currency_code": "USD" }
        }
        """;

    private static string Transaction(string id, decimal amount = 10, string category = "null") =>
        $$"""
        {
            "transaction_id": "{{id}}", "account_id": "a1", "pending_transaction_id": null, "date": "2026-12-01",
            "name": "Coffee", "merchant_name": null, "logo_url": null, "amount": {{amount}},
            "iso_currency_code": "USD", "personal_finance_category": {{category}}, "pending": false
        }
        """;

    private static string Page(
        string cursor,
        bool hasMore,
        string added = "",
        string removed = "",
        string status = "HISTORICAL_UPDATE_COMPLETE") =>
        $$"""
        {
            "added": [{{added}}], "modified": [], "removed": [{{removed}}], "next_cursor": "{{cursor}}",
            "has_more": {{(hasMore ? "true" : "false")}}, "transactions_update_status": "{{status}}"
        }
        """;
}
