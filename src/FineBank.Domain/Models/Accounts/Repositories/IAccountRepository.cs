namespace FineBank.Domain.Models.Accounts.Repositories;

public interface IAccountRepository
{
    void Add(Account account);

    Task<Account?> GetForUserAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Account>> GetAllForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Account>> GetByInstitutionIncludingRemovedAsync(
        Guid userId, string institutionId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Account>> GetByConnectionIncludingRemovedAsync(
        Guid bankConnectionId, CancellationToken cancellationToken);
}
