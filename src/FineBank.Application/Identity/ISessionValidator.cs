namespace FineBank.Application.Identity;

public interface ISessionValidator
{
    Task<bool> ValidateAsync(Guid sessionId, CancellationToken cancellationToken);
}
