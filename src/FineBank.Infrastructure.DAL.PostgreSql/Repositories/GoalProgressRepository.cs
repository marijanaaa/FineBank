using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class GoalProgressRepository(FineBankDbContext dbContext) : IGoalProgressRepository
{
    public void Add(GoalProgressEntry entry) => dbContext.GoalProgressEntries.Add(entry);

    public Task<GoalProgressEntry?> GetForDateAsync(
        Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        dbContext.GoalProgressEntries.SingleOrDefaultAsync(
            x => x.UserId == userId && x.Date == date, cancellationToken);

    public async Task<IReadOnlyList<GoalProgressEntry>> GetBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await dbContext.GoalProgressEntries
            .Where(x => x.UserId == userId && x.Date >= from && x.Date <= to)
            .OrderBy(x => x.Date)
            .ToListAsync(cancellationToken);
}
