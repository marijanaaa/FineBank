namespace FineBank.Domain.Models.Transactions;

public class Transaction
{
    private Transaction(Guid id, Guid userId, Guid accountId)
    {
        Id = id;
        UserId = userId;
        AccountId = accountId;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public Guid AccountId { get; }

    public string ProviderTransactionId { get; private set; } = string.Empty;

    public DateOnly Date { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string? MerchantName { get; private set; }

    public string? LogoUrl { get; private set; }

    /// <summary>Positive is money out, negative is money in.</summary>
    public decimal Amount { get; private set; }

    public string? Currency { get; private set; }

    public TransactionCategory Category { get; private set; }

    public bool IsPending { get; private set; }

    public string Reference => Id.ToString("N")[..8].ToUpperInvariant();

    public static Transaction Create(Guid userId, Guid accountId, TransactionDetails details)
    {
        var transaction = new Transaction(Guid.NewGuid(), userId, accountId);
        transaction.Update(details);
        return transaction;
    }

    public void Update(TransactionDetails details)
    {
        ProviderTransactionId = details.ProviderTransactionId;
        Date = details.Date;
        Description = details.Description;
        MerchantName = details.MerchantName;
        LogoUrl = details.LogoUrl;
        Amount = details.Amount;
        Currency = details.Currency;
        Category = details.Category;
        IsPending = details.IsPending;
    }
}
