namespace FineBank.Domain.Models.BankConnections.Repositories;

public interface IBankConnectionRepository
{
    void Add(BankConnection connection);

    void Remove(BankConnection connection);

    Task<BankConnection?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<BankConnection?> GetForUserAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<BankConnection>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<BankConnection?> LockAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetOutdatedIdsAsync(
        Guid? userId, DateTimeOffset updatedBefore, CancellationToken cancellationToken);
}
