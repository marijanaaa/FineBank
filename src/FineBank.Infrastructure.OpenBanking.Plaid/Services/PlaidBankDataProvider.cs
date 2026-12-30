using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Services;

public class PlaidBankDataProvider(PlaidClient client) : IBankDataProvider
{
    public const int DaysOfHistory = 730;

    private const int TransactionsPerRequest = 500;

    private const int MaximumReadAttempts = 3;

    private static readonly string[] _countries = ["US"];

    public async Task<LinkToken> CreateLinkTokenAsync(
        Guid userId, string? accessToken, CancellationToken cancellationToken)
    {
        var isReconnect = accessToken is not null;
        var response = await client.PostAsync<PlaidLinkTokenResponse>(
            "/link/token/create",
            new
            {
                ClientName = "FineBank",
                Language = "en",
                CountryCodes = _countries,
                User = new { ClientUserId = userId.ToString() },
                AccessToken = accessToken,
                Products = isReconnect ? null : new[] { "transactions" },
                OptionalProducts = isReconnect ? null : new[] { "investments", "liabilities" },
                Transactions = isReconnect ? null : new { DaysRequested = DaysOfHistory }
            },
            cancellationToken);

        return new LinkToken(response.LinkToken, response.Expiration);
    }

    public async Task<BankAccess> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken)
    {
        var response = await client.PostAsync<PlaidExchangeResponse>(
            "/item/public_token/exchange", new { PublicToken = publicToken }, cancellationToken);
        return new BankAccess(response.ItemId, response.AccessToken);
    }

    public async Task<Bank> GetBankAsync(string accessToken, CancellationToken cancellationToken)
    {
        var item = await client.PostAsync<PlaidItemResponse>(
            "/item/get", new { AccessToken = accessToken }, cancellationToken);
        var institutionId = Throw.OnNull(
            item.Item.InstitutionId, () => new BankDataUnavailableException("INSTITUTION_MISSING"));

        var response = await client.PostAsync<PlaidInstitutionResponse>(
            "/institutions/get_by_id",
            new
            {
                InstitutionId = institutionId,
                CountryCodes = _countries,
                Options = new { IncludeOptionalMetadata = true }
            },
            cancellationToken);

        return new Bank(institutionId, response.Institution.Name, response.Institution.Logo);
    }

    public async Task<IReadOnlyList<BankAccount>> GetAccountsAsync(string accessToken, CancellationToken cancellationToken)
    {
        var response = await client.PostAsync<PlaidAccountsResponse>(
            "/accounts/get", new { AccessToken = accessToken }, cancellationToken);
        return response.Accounts.Select(PlaidMapper.ToBankAccount).OfType<BankAccount>().ToList();
    }

    public async Task<BankTransactionChanges> GetTransactionChangesAsync(
        string accessToken, string? cursor, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await ReadAllPagesAsync(accessToken, cursor, cancellationToken);
            }
            catch (BankDataUnavailableException exception) when (
                exception.ErrorCode == PlaidErrorCodes.ChangedDuringPagination && attempt < MaximumReadAttempts)
            {
            }
        }
    }

    public async Task<IReadOnlyList<BankRecurringOutflow>> GetRecurringOutflowsAsync(
        string accessToken, CancellationToken cancellationToken)
    {
        var response = await client.PostAsync<PlaidRecurringTransactionsResponse>(
            "/transactions/recurring/get", new { AccessToken = accessToken }, cancellationToken);
        return response.OutflowStreams
            .Where(x => x.IsActive && x.PredictedNextDate.HasValue)
            .Select(PlaidMapper.ToBankRecurringOutflow)
            .ToList();
    }

    public async Task EndAccessAsync(string accessToken, CancellationToken cancellationToken)
    {
        try
        {
            await client.PostAsync<PlaidEmptyResponse>(
                "/item/remove", new { AccessToken = accessToken }, cancellationToken);
        }
        catch (BankDataUnavailableException exception) when (
            exception.ErrorCode is PlaidErrorCodes.ItemNotFound or PlaidErrorCodes.InvalidAccessToken)
        {
        }
    }

    private async Task<BankTransactionChanges> ReadAllPagesAsync(
        string accessToken, string? cursor, CancellationToken cancellationToken)
    {
        var changed = new List<BankTransaction>();
        var removedIds = new List<string>();
        PlaidTransactionsResponse page;

        do
        {
            page = await client.PostAsync<PlaidTransactionsResponse>(
                "/transactions/sync",
                new { AccessToken = accessToken, Cursor = cursor, Count = TransactionsPerRequest },
                cancellationToken);

            changed.AddRange(page.Added.Concat(page.Modified).Select(PlaidMapper.ToBankTransaction));
            removedIds.AddRange(page.Removed.Select(x => x.TransactionId));
            cursor = string.IsNullOrEmpty(page.NextCursor) ? null : page.NextCursor;
        }
        while (page.HasMore);

        var history = page.TransactionsUpdateStatus switch
        {
            "HISTORICAL_UPDATE_COMPLETE" => BankHistoryStatus.Complete,
            "INITIAL_UPDATE_COMPLETE" => BankHistoryStatus.RecentOnly,
            _ => BankHistoryStatus.NotReady
        };
        return new BankTransactionChanges(changed, removedIds, cursor, history);
    }
}
