namespace FineBank.Domain.Models.Goals;

public class GoalProgressEntry
{
    private GoalProgressEntry(Guid id, Guid userId, DateOnly date, decimal amount)
    {
        Id = id;
        UserId = userId;
        Date = date;
        Amount = amount;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public DateOnly Date { get; }

    public decimal Amount { get; private set; }

    public static GoalProgressEntry Create(Guid userId, DateOnly date, decimal amount) =>
        new(Guid.NewGuid(), userId, date, amount);

    public void Update(decimal amount) => Amount = amount;
}
