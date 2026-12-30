namespace FineBank.Domain.Models.Bills.Repositories;

public interface IBillRepository
{
    void Add(Bill bill);

    Task<IReadOnlyList<Bill>> GetByAccountIdsAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<Bill>> GetActiveForUserAsync(Guid userId, CancellationToken cancellationToken);
}
