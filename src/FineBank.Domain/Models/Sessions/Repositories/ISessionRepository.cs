namespace FineBank.Domain.Models.Sessions.Repositories;

public interface ISessionRepository
{
    void Add(Session session);

    Task<Session?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task RecordActivityAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken);

    Task RemoveAsync(Guid id, CancellationToken cancellationToken);

    Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task RemoveAllForUserExceptAsync(Guid userId, Guid exceptSessionId, CancellationToken cancellationToken);

    Task RemoveStartedBeforeAsync(Guid userId, DateTimeOffset startedBefore, CancellationToken cancellationToken);
}
