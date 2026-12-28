using FineBank.Domain.Models.Transactions;
using FineBank.Domain.Models.Transactions.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class TransactionRepository(FineBankDbContext dbContext) : ITransactionRepository
{
    public void Add(Transaction transaction) => dbContext.Transactions.Add(transaction);

    public async Task<IReadOnlyList<Transaction>> GetByProviderIdsAsync(
        IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken) =>
        await dbContext.Transactions
            .Where(x => providerTransactionIds.Contains(x.ProviderTransactionId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Transaction>> GetPageAsync(
        Guid userId,
        Guid? accountId,
        TransactionFilter filter,
        TransactionPosition? after,
        int limit,
        CancellationToken cancellationToken)
    {
        var transactions = dbContext.Transactions.AsNoTracking().Where(x => x.UserId == userId);

        if (accountId is not null)
            transactions = transactions.Where(x => x.AccountId == accountId);

        transactions = filter switch
        {
            TransactionFilter.Revenue => transactions.Where(
                x => x.Amount < 0 && x.Category != TransactionCategory.Transfer),
            TransactionFilter.Expenses => transactions.Where(
                x => x.Amount > 0 && x.Category != TransactionCategory.Transfer),
            _ => transactions
        };

        if (after is not null)
            transactions = transactions.Where(
                x => x.Date < after.Date || (x.Date == after.Date && x.Id.CompareTo(after.Id) < 0));

        return await transactions
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public Task RemoveByProviderIdsAsync(
        Guid bankConnectionId, IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken) =>
        InConnection(bankConnectionId)
            .Where(x => providerTransactionIds.Contains(x.ProviderTransactionId))
            .ExecuteDeleteAsync(cancellationToken);

    public Task RemoveAllExceptAsync(
        Guid bankConnectionId, IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken) =>
        InConnection(bankConnectionId)
            .Where(x => !providerTransactionIds.Contains(x.ProviderTransactionId))
            .ExecuteDeleteAsync(cancellationToken);

    public Task RemoveAllForAccountAsync(Guid accountId, CancellationToken cancellationToken) =>
        dbContext.Transactions.Where(x => x.AccountId == accountId).ExecuteDeleteAsync(cancellationToken);

    private IQueryable<Transaction> InConnection(Guid bankConnectionId) =>
        dbContext.Transactions.Where(x => dbContext.Accounts
            .Any(a => a.Id == x.AccountId && a.BankConnectionId == bankConnectionId));
}
