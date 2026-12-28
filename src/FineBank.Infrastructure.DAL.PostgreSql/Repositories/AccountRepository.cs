using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class AccountRepository(FineBankDbContext dbContext) : IAccountRepository
{
    public void Add(Account account) => dbContext.Accounts.Add(account);

    public Task<Account?> GetForUserAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        dbContext.Accounts
            .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId && !x.IsRemoved, cancellationToken);

    public async Task<IReadOnlyList<Account>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.Accounts
            .AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsRemoved)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Account>> GetByInstitutionIncludingRemovedAsync(
        Guid userId, string institutionId, CancellationToken cancellationToken) =>
        await dbContext.Accounts
            .Where(x => x.UserId == userId)
            .Where(x => dbContext.BankConnections
                .Any(c => c.Id == x.BankConnectionId && c.InstitutionId == institutionId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Account>> GetByConnectionIncludingRemovedAsync(
        Guid bankConnectionId, CancellationToken cancellationToken) =>
        await dbContext.Accounts.Where(x => x.BankConnectionId == bankConnectionId).ToListAsync(cancellationToken);
}
