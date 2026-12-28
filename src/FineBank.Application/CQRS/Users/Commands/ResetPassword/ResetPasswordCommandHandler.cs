using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Sessions.Repositories;
using FineBank.Domain.UnitOfWork;

namespace FineBank.Application.CQRS.Users.Commands.ResetPassword;

public class ResetPasswordCommandHandler(
    IUserAccountService userAccountService,
    ISessionRepository sessionRepository,
    IUnitOfWork unitOfWork)
{
    public Task Handle(ResetPasswordCommand command, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async () =>
            {
                var userId = Throw.OnNull(
                    await userAccountService.ResetPasswordAsync(
                        command.Email.Trim(), command.Token, command.NewPassword, cancellationToken),
                    () => new InvalidPasswordResetLinkException());

                await sessionRepository.RemoveAllForUserAsync(userId, cancellationToken);
            },
            cancellationToken);
}
