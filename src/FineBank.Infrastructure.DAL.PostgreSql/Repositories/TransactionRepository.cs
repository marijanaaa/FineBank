using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Expenses;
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

    public async Task<IReadOnlyList<Transaction>> SearchAsync(
        Guid userId, string query, int limit, CancellationToken cancellationToken) =>
        await dbContext.Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Where(x => EF.Functions.ILike(x.Description, $"%{query}%")
                || (x.MerchantName != null && EF.Functions.ILike(x.MerchantName, $"%{query}%")))
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.Id)
            .Take(limit)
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
            TransactionFilter.Expenses => OnlyExpenses(transactions),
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

    public Task<DateOnly?> GetFirstDateAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Transactions
            .Where(x => x.UserId == userId)
            .MinAsync(x => (DateOnly?)x.Date, cancellationToken);

    public async Task<IReadOnlyList<Transaction>> GetExpensesAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await ExpensesBetween(userId, from, to).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DailyExpense>> GetDailyExpensesAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await ExpensesBetween(userId, from, to)
            .GroupBy(x => x.Date)
            .Select(x => new DailyExpense(x.Key, x.Sum(t => t.Amount)))
            .ToListAsync(cancellationToken);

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

    private static IQueryable<Transaction> OnlyExpenses(IQueryable<Transaction> transactions) =>
        transactions.Where(x => x.Amount > 0 && x.Category != TransactionCategory.Transfer);

    private IQueryable<Transaction> ExpensesBetween(Guid userId, DateOnly from, DateOnly to) =>
        OnlyExpenses(dbContext.Transactions.AsNoTracking())
            .Where(x => x.UserId == userId && x.Date >= from && x.Date <= to && x.Currency == TotalBalance.Currency);

    private IQueryable<Transaction> InConnection(Guid bankConnectionId) =>
        dbContext.Transactions.Where(x => dbContext.Accounts
            .Any(a => a.Id == x.AccountId && a.BankConnectionId == bankConnectionId));
}
