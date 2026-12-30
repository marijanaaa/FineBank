using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Domain.Models.Transactions;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class CategoryLimitRepository(FineBankDbContext dbContext) : ICategoryLimitRepository
{
    public void Add(CategoryLimit limit) => dbContext.CategoryLimits.Add(limit);

    public Task<CategoryLimit?> GetForUserAsync(
        Guid userId, TransactionCategory category, CancellationToken cancellationToken) =>
        dbContext.CategoryLimits
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Category == category, cancellationToken);

    public async Task<IReadOnlyList<CategoryLimit>> GetAllForUserAsync(
        Guid userId, CancellationToken cancellationToken) =>
        await dbContext.CategoryLimits.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
}
