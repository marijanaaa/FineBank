using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class BankConnectionRepository(FineBankDbContext dbContext) : IBankConnectionRepository
{
    public void Add(BankConnection connection) => dbContext.BankConnections.Add(connection);

    public void Remove(BankConnection connection) => dbContext.BankConnections.Remove(connection);

    public Task<BankConnection?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.BankConnections.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<BankConnection?> GetForUserAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        dbContext.BankConnections
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<BankConnection>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.BankConnections
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.ConnectedAt)
            .ToListAsync(cancellationToken);

    public async Task<BankConnection?> LockAsync(Guid id, CancellationToken cancellationToken) =>
        (await dbContext.BankConnections
            .FromSql($"SELECT * FROM bank_connections WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken))
        .SingleOrDefault();

    public async Task<IReadOnlyList<Guid>> GetOutdatedIdsAsync(
        Guid? userId, DateTimeOffset updatedBefore, CancellationToken cancellationToken) =>
        await dbContext.BankConnections
            .Where(x => userId == null || x.UserId == userId)
            .Where(x => x.Status == BankConnectionStatus.Loading || x.Status == BankConnectionStatus.Ready)
            .Where(x => x.HasLastUpdateFailed || x.LastUpdatedAt == null || x.LastUpdatedAt < updatedBefore)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
}
