namespace FineBank.Domain.Models.BankConnections.Repositories;

public interface IBankConnectionRepository
{
    void Add(BankConnection connection);

    void Remove(BankConnection connection);

    Task<BankConnection?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<BankConnection?> GetForUserAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<BankConnection>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the connection until the transaction ends, so that two operations cannot change its data at the same time.
    /// </summary>
    Task<BankConnection?> LockAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Finds connections whose last update failed or is older than the given time. Expired connections are left out.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetOutdatedIdsAsync(
        Guid? userId, DateTimeOffset updatedBefore, CancellationToken cancellationToken);
}
