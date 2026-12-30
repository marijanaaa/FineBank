using FineBank.Domain.Models.Expenses;

namespace FineBank.Domain.Models.Transactions.Repositories;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<IReadOnlyList<Transaction>> GetByProviderIdsAsync(
        IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> SearchAsync(
        Guid userId, string query, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> GetPageAsync(
        Guid userId,
        Guid? accountId,
        TransactionFilter filter,
        TransactionPosition? after,
        int limit,
        CancellationToken cancellationToken);

    Task<DateOnly?> GetFirstDateAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> GetExpensesAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task<IReadOnlyList<DailyExpense>> GetDailyExpensesAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task RemoveByProviderIdsAsync(
        Guid bankConnectionId, IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken);

    Task RemoveAllExceptAsync(
        Guid bankConnectionId, IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken);

    Task RemoveAllForAccountAsync(Guid accountId, CancellationToken cancellationToken);
}
