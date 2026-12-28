using FineBank.Application.CQRS.BankConnections.Commands.SyncOutdatedConnections;
using FineBank.Application.CQRS.Users.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Sessions;
using FineBank.Domain.Models.Sessions.Repositories;
using FineBank.Domain.UnitOfWork;

using Wolverine;

namespace FineBank.Application.CQRS.Users.Commands.LogIn;

public class LogInCommandHandler(
    IUserAccountService userAccountService,
    ISessionRepository sessionRepository,
    IUnitOfWork unitOfWork,
    IMessageBus messageBus,
    TimeProvider timeProvider)
{
    public async Task<LogInResult> Handle(LogInCommand command, CancellationToken cancellationToken)
    {
        var user = Throw.OnNull(
            await userAccountService.VerifyPasswordAsync(command.Email.Trim(), command.Password, cancellationToken),
            () => new InvalidCredentialsException());

        var now = timeProvider.GetUtcNow();
        await sessionRepository.RemoveStartedBeforeAsync(user.Id, now - Session.MaximumDuration, cancellationToken);

        var session = Session.Start(user.Id, command.KeepSignedIn, now);
        sessionRepository.Add(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await messageBus.PublishAsync(new SyncOutdatedConnectionsCommand(user.Id));

        return new LogInResult(session.Id, UserResponseDto.FromDomain(user));
    }
}
