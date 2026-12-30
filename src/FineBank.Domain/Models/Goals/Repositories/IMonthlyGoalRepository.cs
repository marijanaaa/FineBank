namespace FineBank.Domain.Models.Goals.Repositories;

public interface IMonthlyGoalRepository
{
    void Add(MonthlyGoal goal);

    Task<MonthlyGoal?> GetForUserAsync(Guid userId, DateOnly month, CancellationToken cancellationToken);

    Task<MonthlyGoal?> GetLatestBeforeAsync(Guid userId, DateOnly month, CancellationToken cancellationToken);
}
