using FineBank.Domain.Models.Sessions;
using FineBank.Domain.Models.Sessions.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;

using Microsoft.EntityFrameworkCore;

namespace FineBank.Infrastructure.DAL.PostgreSql.Repositories;

public class SessionRepository(FineBankDbContext dbContext) : ISessionRepository
{
    public void Add(Session session) => dbContext.Sessions.Add(session);

    public Task<Session?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Sessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task RecordActivityAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken) =>
        dbContext.Sessions
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.LastActivityAt, now), cancellationToken);

    public Task RemoveAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Sessions.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken);

    public Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Sessions.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    public Task RemoveAllForUserExceptAsync(Guid userId, Guid exceptSessionId, CancellationToken cancellationToken) =>
        dbContext.Sessions
            .Where(x => x.UserId == userId && x.Id != exceptSessionId)
            .ExecuteDeleteAsync(cancellationToken);

    public Task RemoveStartedBeforeAsync(Guid userId, DateTimeOffset startedBefore, CancellationToken cancellationToken) =>
        dbContext.Sessions
            .Where(x => x.UserId == userId && x.StartedAt < startedBefore)
            .ExecuteDeleteAsync(cancellationToken);
}
