namespace FineBank.Application.Identity;

public interface ICurrentUser
{
    Guid UserId { get; }

    Guid SessionId { get; }
}
