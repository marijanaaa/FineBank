using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class MonthlyGoalRepository(FineBankDbContext dbContext) : IMonthlyGoalRepository
{
    public void Add(MonthlyGoal goal) => dbContext.MonthlyGoals.Add(goal);

    public Task<MonthlyGoal?> GetForUserAsync(Guid userId, DateOnly month, CancellationToken cancellationToken) =>
        dbContext.MonthlyGoals.SingleOrDefaultAsync(x => x.UserId == userId && x.Month == month, cancellationToken);

    public Task<MonthlyGoal?> GetLatestBeforeAsync(Guid userId, DateOnly month, CancellationToken cancellationToken) =>
        dbContext.MonthlyGoals
            .Where(x => x.UserId == userId && x.Month < month)
            .OrderByDescending(x => x.Month)
            .FirstOrDefaultAsync(cancellationToken);
}
