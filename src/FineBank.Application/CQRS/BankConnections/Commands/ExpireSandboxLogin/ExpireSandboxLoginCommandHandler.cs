using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.BankConnections.Repositories;

namespace FineBank.Application.CQRS.BankConnections.Commands.ExpireSandboxLogin;

public class ExpireSandboxLoginCommandHandler(
    IBankConnectionRepository connectionRepository,
    IAccessTokenProtector accessTokenProtector,
    ISandboxBank sandboxBank,
    ICurrentUser currentUser)
{
    public async Task Handle(ExpireSandboxLoginCommand command, CancellationToken cancellationToken)
    {
        var connection = Throw.OnNull(
            await connectionRepository.GetForUserAsync(currentUser.UserId, command.ConnectionId, cancellationToken),
            () => new EntityNotFoundException("Bank connection"));

        await sandboxBank.ExpireLoginAsync(
            accessTokenProtector.Decrypt(connection.EncryptedAccessToken), cancellationToken);
    }
}
