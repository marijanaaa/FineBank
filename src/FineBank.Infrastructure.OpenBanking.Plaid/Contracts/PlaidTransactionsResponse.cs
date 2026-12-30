namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidTransactionsResponse(
    IReadOnlyList<PlaidTransaction> Added,
    IReadOnlyList<PlaidTransaction> Modified,
    IReadOnlyList<PlaidRemovedTransaction> Removed,
    string? NextCursor,
    bool HasMore,
    string? TransactionsUpdateStatus);
