using FineBank.Domain.Models.Sessions.Repositories;

namespace FineBank.Application.Identity;

public class SessionValidator(ISessionRepository sessionRepository, TimeProvider timeProvider) : ISessionValidator
{
    public async Task<bool> ValidateAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        if (session is null)
            return false;

        var now = timeProvider.GetUtcNow();
        if (session.IsExpired(now))
        {
            await sessionRepository.RemoveAsync(sessionId, cancellationToken);
            return false;
        }

        await sessionRepository.RecordActivityAsync(sessionId, now, cancellationToken);
        return true;
    }
}
