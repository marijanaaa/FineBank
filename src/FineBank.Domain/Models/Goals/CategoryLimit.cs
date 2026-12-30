using FineBank.Domain.Models.Transactions;

namespace FineBank.Domain.Models.Goals;

public class CategoryLimit
{
    private CategoryLimit(Guid id, Guid userId, TransactionCategory category, decimal amount)
    {
        Id = id;
        UserId = userId;
        Category = category;
        Amount = amount;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public TransactionCategory Category { get; }

    public decimal Amount { get; private set; }

    public static CategoryLimit Create(Guid userId, TransactionCategory category, decimal amount) =>
        new(Guid.NewGuid(), userId, category, amount);

    public void Change(decimal amount) => Amount = amount;
}
