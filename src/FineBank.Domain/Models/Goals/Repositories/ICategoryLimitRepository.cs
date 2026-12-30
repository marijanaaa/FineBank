using FineBank.Domain.Models.Transactions;

namespace FineBank.Domain.Models.Goals.Repositories;

public interface ICategoryLimitRepository
{
    void Add(CategoryLimit limit);

    Task<CategoryLimit?> GetForUserAsync(Guid userId, TransactionCategory category, CancellationToken cancellationToken);

    Task<IReadOnlyList<CategoryLimit>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken);
}
