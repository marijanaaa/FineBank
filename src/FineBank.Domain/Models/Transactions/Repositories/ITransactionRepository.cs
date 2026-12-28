namespace FineBank.Domain.Models.Transactions.Repositories;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<IReadOnlyList<Transaction>> GetByProviderIdsAsync(
        IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken);

    /// <summary>Returns transactions from newest to oldest, without those of removed accounts.</summary>
    Task<IReadOnlyList<Transaction>> GetPageAsync(
        Guid userId,
        Guid? accountId,
        TransactionFilter filter,
        TransactionPosition? after,
        int limit,
        CancellationToken cancellationToken);

    Task RemoveByProviderIdsAsync(
        Guid bankConnectionId, IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken);

    Task RemoveAllExceptAsync(
        Guid bankConnectionId, IReadOnlyCollection<string> providerTransactionIds, CancellationToken cancellationToken);

    Task RemoveAllForAccountAsync(Guid accountId, CancellationToken cancellationToken);
}
