namespace FineBank.Application.Notifications;

public interface IEmailLimiter
{
    bool TryAcquire(string email);
}
