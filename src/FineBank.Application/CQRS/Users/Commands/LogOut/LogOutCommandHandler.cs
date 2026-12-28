using FineBank.Application.Identity;
using FineBank.Domain.Models.Sessions.Repositories;

namespace FineBank.Application.CQRS.Users.Commands.LogOut;

public class LogOutCommandHandler(ISessionRepository sessionRepository, ICurrentUser currentUser)
{
    public Task Handle(LogOutCommand command, CancellationToken cancellationToken) =>
        sessionRepository.RemoveAsync(currentUser.SessionId, cancellationToken);
}
