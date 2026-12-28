using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.BankConnections.Repositories;

namespace FineBank.Application.CQRS.BankConnections.Commands.CreateLinkToken;

public class CreateLinkTokenCommandHandler(
    IBankConnectionRepository connectionRepository,
    IBankDataProvider bankDataProvider,
    IAccessTokenProtector accessTokenProtector,
    ICurrentUser currentUser)
{
    public async Task<LinkTokenResponseDto> Handle(CreateLinkTokenCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        string? accessToken = null;

        if (command.ReconnectId is { } connectionId)
        {
            var connection = Throw.OnNull(
                await connectionRepository.GetForUserAsync(userId, connectionId, cancellationToken),
                () => new EntityNotFoundException("Bank connection"));
            accessToken = accessTokenProtector.Decrypt(connection.EncryptedAccessToken);
        }

        var linkToken = await bankDataProvider.CreateLinkTokenAsync(userId, accessToken, cancellationToken);
        return new LinkTokenResponseDto(linkToken.Value, linkToken.ExpiresAt);
    }
}
