namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidError(string? ErrorCode);

public record PlaidEmptyResponse;

public record PlaidLinkTokenResponse(string LinkToken, DateTimeOffset Expiration);

public record PlaidPublicTokenResponse(string PublicToken);

public record PlaidExchangeResponse(string AccessToken, string ItemId);

public record PlaidItemResponse(PlaidItem Item);

public record PlaidItem(string? InstitutionId);

public record PlaidInstitutionResponse(PlaidInstitution Institution);

public record PlaidInstitution(string Name, string? Logo);

public record PlaidAccountsResponse(IReadOnlyList<PlaidAccount> Accounts);

public record PlaidAccount(
    string AccountId, string Name, string? Mask, string Type, string? Subtype, PlaidBalances Balances);

public record PlaidBalances(decimal? Current, string? IsoCurrencyCode);

public record PlaidTransactionsResponse(
    IReadOnlyList<PlaidTransaction> Added,
    IReadOnlyList<PlaidTransaction> Modified,
    IReadOnlyList<PlaidRemovedTransaction> Removed,
    string? NextCursor,
    bool HasMore,
    string? TransactionsUpdateStatus);

public record PlaidTransaction(
    string TransactionId,
    string AccountId,
    string? PendingTransactionId,
    DateOnly Date,
    string Name,
    string? MerchantName,
    string? LogoUrl,
    decimal Amount,
    string? IsoCurrencyCode,
    PlaidCategory? PersonalFinanceCategory,
    bool Pending);

public record PlaidCategory(string? Primary, string? Detailed);

public record PlaidRemovedTransaction(string TransactionId);
