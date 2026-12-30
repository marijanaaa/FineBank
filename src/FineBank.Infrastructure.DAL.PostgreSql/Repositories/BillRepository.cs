using FineBank.Domain.Models.Bills;
using FineBank.Domain.Models.Bills.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class BillRepository(FineBankDbContext dbContext) : IBillRepository
{
    public void Add(Bill bill) => dbContext.Bills.Add(bill);

    public async Task<IReadOnlyList<Bill>> GetByAccountIdsAsync(
        IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken) =>
        await dbContext.Bills.Where(x => accountIds.Contains(x.AccountId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Bill>> GetActiveForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.Bills
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.IsActive)
            .OrderBy(x => x.NextDueDate)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
}
