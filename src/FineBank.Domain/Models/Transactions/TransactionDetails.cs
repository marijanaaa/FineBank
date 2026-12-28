namespace FineBank.Domain.Models.Transactions;

public record TransactionDetails(
    string ProviderTransactionId,
    DateOnly Date,
    string Description,
    string? MerchantName,
    string? LogoUrl,
    decimal Amount,
    string? Currency,
    TransactionCategory Category,
    bool IsPending);
