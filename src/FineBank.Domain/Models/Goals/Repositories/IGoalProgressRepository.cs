namespace FineBank.Domain.Models.Goals.Repositories;

public interface IGoalProgressRepository
{
    void Add(GoalProgressEntry entry);

    Task<GoalProgressEntry?> GetForDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);

    Task<IReadOnlyList<GoalProgressEntry>> GetBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);
}
