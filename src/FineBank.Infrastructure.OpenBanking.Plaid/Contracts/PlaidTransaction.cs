namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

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
