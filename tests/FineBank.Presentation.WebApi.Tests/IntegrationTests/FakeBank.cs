using System.Collections.Concurrent;

using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Bills;
using FineBank.Domain.Models.Transactions;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests;

public class FakeBank : IBankDataProvider, ISandboxBank
{
    private readonly ConcurrentDictionary<string, Login> _loginsByAccessToken = new();

    public Login LogIn(string institutionId, params BankAccount[] accounts)
    {
        var login = new Login(institutionId, accounts);
        _loginsByAccessToken[login.AccessToken] = login;
        return login;
    }

    public static BankAccount Account(
        string name = "Checking", AccountType type = AccountType.Checking, decimal balance = 100) =>
        new($"account-{Guid.NewGuid():N}", name, "1000", type, balance, "USD");

    public Task<LinkToken> CreateLinkTokenAsync(Guid userId, string? accessToken, CancellationToken cancellationToken) =>
        Task.FromResult(new LinkToken(accessToken is null ? "link-new" : "link-renew", DateTimeOffset.UtcNow.AddHours(4)));

    public Task<BankAccess> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken)
    {
        var login = _loginsByAccessToken.Values.SingleOrDefault(x => x.PublicToken == publicToken)
            ?? throw new InvalidBankLoginException();
        return Task.FromResult(new BankAccess($"item-{login.AccessToken}", login.AccessToken));
    }

    public Task<Bank> GetBankAsync(string accessToken, CancellationToken cancellationToken) =>
        Task.FromResult(new Bank(Get(accessToken).InstitutionId, "Test Bank", null));

    public Task<IReadOnlyList<BankAccount>> GetAccountsAsync(string accessToken, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<BankAccount>>(Get(accessToken).Accounts);

    public Task<BankTransactionChanges> GetTransactionChangesAsync(
        string accessToken, string? cursor, CancellationToken cancellationToken) =>
        Task.FromResult(Get(accessToken).GetChanges(cursor));

    public Task<IReadOnlyList<BankRecurringOutflow>> GetRecurringOutflowsAsync(
        string accessToken, CancellationToken cancellationToken) =>
        Task.FromResult(Get(accessToken).RecurringOutflows);

    public Task EndAccessAsync(string accessToken, CancellationToken cancellationToken)
    {
        _loginsByAccessToken[accessToken].HasEnded = true;
        return Task.CompletedTask;
    }

    public Task<string> CreatePublicTokenAsync(string username, CancellationToken cancellationToken) =>
        Task.FromResult(LogIn($"sandbox-{username}", Account()).PublicToken);

    public Task ExpireLoginAsync(string accessToken, CancellationToken cancellationToken)
    {
        _loginsByAccessToken[accessToken].IsExpired = true;
        return Task.CompletedTask;
    }

    private Login Get(string accessToken)
    {
        var login = _loginsByAccessToken[accessToken];
        if (login.IsExpired)
            throw new BankReconnectRequiredException();
        if (login.IsUnavailable || login.HasEnded)
            throw new BankDataUnavailableException("TEST");
        return login;
    }

    public class Login(string institutionId, IReadOnlyList<BankAccount> accounts)
    {
        private readonly List<(BankTransaction? Changed, string? RemovedId)> _changes = [];

        public string PublicToken { get; } = $"public-{Guid.NewGuid():N}";

        public string AccessToken { get; } = $"access-{Guid.NewGuid():N}";

        public string InstitutionId => institutionId;

        public IReadOnlyList<BankAccount> Accounts { get; set; } = accounts;

        public volatile bool IsExpired;

        public volatile bool IsUnavailable;

        public volatile bool HasEnded;

        public Login Change(
            string id,
            decimal amount = 10,
            string date = "2026-12-01",
            TransactionCategory category = TransactionCategory.Food,
            bool isPending = false,
            string? replacesPending = null,
            BankAccount? account = null,
            string? logoUrl = null)
        {
            var details = new TransactionDetails(
                Unique(id), DateOnly.Parse(date), id, null, logoUrl, amount, "USD", category, isPending);
            var transaction = new BankTransaction(
                (account ?? Accounts[0]).ProviderAccountId, replacesPending is null ? null : Unique(replacesPending), details);
            lock (_changes)
                _changes.Add((transaction, null));
            return this;
        }

        public Login Remove(string id)
        {
            lock (_changes)
                _changes.Add((null, Unique(id)));
            return this;
        }

        public IReadOnlyList<BankRecurringOutflow> RecurringOutflows { get; private set; } = [];

        public Login RecurringOutflow(
            string name,
            decimal amount = 50,
            string nextDueDate = "2027-01-01",
            string lastChargeDate = "2026-12-01",
            BillFrequency frequency = BillFrequency.Monthly,
            BankAccount? account = null,
            string? transactionId = null)
        {
            var streamId = Unique(name);
            RecurringOutflows =
            [
                .. RecurringOutflows.Where(x => x.ProviderStreamId != streamId),
                new BankRecurringOutflow(
                    (account ?? Accounts[0]).ProviderAccountId,
                    streamId,
                    name,
                    frequency,
                    amount,
                    DateOnly.Parse(nextDueDate),
                    DateOnly.Parse(lastChargeDate),
                    transactionId is null ? null : Unique(transactionId))
            ];
            return this;
        }

        public BankTransactionChanges GetChanges(string? cursor)
        {
            lock (_changes)
            {
                var changes = _changes.Skip(int.Parse(cursor ?? "0")).ToList();
                var removedIds = changes.Select(x => x.RemovedId).OfType<string>().ToList();
                return new BankTransactionChanges(
                    changes
                        .Select(x => x.Changed)
                        .OfType<BankTransaction>()
                        .Where(x => !removedIds.Contains(x.Details.ProviderTransactionId))
                        .ToList(),
                    removedIds,
                    _changes.Count.ToString(),
                    BankHistoryStatus.Complete);
            }
        }

        private string Unique(string id) => $"{id}-{AccessToken}";
    }
}
