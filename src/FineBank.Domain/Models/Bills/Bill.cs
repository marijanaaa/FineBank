namespace FineBank.Domain.Models.Bills;

public class Bill
{
    private Bill(Guid id, Guid userId, Guid accountId, string providerStreamId)
    {
        Id = id;
        UserId = userId;
        AccountId = accountId;
        ProviderStreamId = providerStreamId;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public Guid AccountId { get; }

    public string ProviderStreamId { get; }

    public string Name { get; private set; } = string.Empty;

    public BillFrequency Frequency { get; private set; }

    public decimal Amount { get; private set; }

    public DateOnly NextDueDate { get; private set; }

    public DateOnly LastChargeDate { get; private set; }

    public string? LatestProviderTransactionId { get; private set; }

    public bool IsActive { get; private set; } = true;

    public static Bill Create(
        Guid userId,
        Guid accountId,
        string providerStreamId,
        string name,
        BillFrequency frequency,
        decimal amount,
        DateOnly nextDueDate,
        DateOnly lastChargeDate,
        string? latestProviderTransactionId) =>
        new(Guid.NewGuid(), userId, accountId, providerStreamId)
        {
            Name = name,
            Frequency = frequency,
            Amount = amount,
            NextDueDate = nextDueDate,
            LastChargeDate = lastChargeDate,
            LatestProviderTransactionId = latestProviderTransactionId
        };

    public void UpdateFromBank(
        string name,
        BillFrequency frequency,
        decimal amount,
        DateOnly nextDueDate,
        DateOnly lastChargeDate,
        string? latestProviderTransactionId)
    {
        Name = name;
        Frequency = frequency;
        Amount = amount;
        NextDueDate = nextDueDate;
        LastChargeDate = lastChargeDate;
        LatestProviderTransactionId = latestProviderTransactionId;
        IsActive = true;
    }

    public void Deactivate() => IsActive = false;
}
