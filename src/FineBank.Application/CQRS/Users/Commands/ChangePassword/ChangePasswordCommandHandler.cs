using FineBank.Application.Identity;
using FineBank.Domain.Models.Sessions.Repositories;

namespace FineBank.Application.CQRS.Users.Commands.ChangePassword;

public class ChangePasswordCommandHandler(
    IUserAccountService userAccountService,
    ISessionRepository sessionRepository,
    ICurrentUser currentUser)
{
    public async Task Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        await userAccountService.ChangePasswordAsync(
            currentUser.UserId, command.OldPassword, command.NewPassword, cancellationToken);

        await sessionRepository.RemoveAllForUserExceptAsync(
            currentUser.UserId, currentUser.SessionId, cancellationToken);
    }
}
