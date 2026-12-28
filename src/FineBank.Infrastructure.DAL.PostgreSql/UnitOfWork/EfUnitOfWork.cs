using FineBank.Domain.UnitOfWork;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

namespace FineBank.Infrastructure.DAL.PostgreSql.UnitOfWork;

public class EfUnitOfWork(FineBankDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await action();
        await transaction.CommitAsync(cancellationToken);
    }
}
