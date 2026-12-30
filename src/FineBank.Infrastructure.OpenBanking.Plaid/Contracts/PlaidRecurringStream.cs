namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidRecurringStream(
    string StreamId,
    string AccountId,
    string Description,
    string? MerchantName,
    string Frequency,
    PlaidAmount LastAmount,
    DateOnly? PredictedNextDate,
    DateOnly LastDate,
    IReadOnlyList<string> TransactionIds,
    bool IsActive);
