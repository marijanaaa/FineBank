namespace FineBank.Domain.Models.Goals;

public class MonthlyGoal
{
    private MonthlyGoal(Guid id, Guid userId, DateOnly month, decimal targetAmount, decimal presentAmount)
    {
        Id = id;
        UserId = userId;
        Month = month;
        TargetAmount = targetAmount;
        PresentAmount = presentAmount;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public DateOnly Month { get; }

    public decimal TargetAmount { get; private set; }

    public decimal PresentAmount { get; private set; }

    public static MonthlyGoal Create(Guid userId, DateOnly month, decimal targetAmount, decimal presentAmount) =>
        new(Guid.NewGuid(), userId, month, targetAmount, presentAmount);

    public static MonthlyGoal StartNewMonth(Guid userId, DateOnly month, MonthlyGoal? previousMonth) =>
        new(Guid.NewGuid(), userId, month, previousMonth?.TargetAmount ?? 0, 0);

    public void Update(decimal targetAmount, decimal presentAmount)
    {
        TargetAmount = targetAmount;
        PresentAmount = presentAmount;
    }
}
