using FineBank.Application.CQRS.BankConnections.Commands.SyncBankConnection;
using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.BankConnections.Repositories;

using Wolverine;

namespace FineBank.Application.CQRS.BankConnections.Commands.RequestBankUpdate;

public class RequestBankUpdateCommandHandler(
    IBankConnectionRepository connectionRepository,
    ICurrentUser currentUser,
    IMessageBus messageBus)
{
    public async Task Handle(RequestBankUpdateCommand command, CancellationToken cancellationToken)
    {
        var connection = Throw.OnNull(
            await connectionRepository.GetForUserAsync(currentUser.UserId, command.ConnectionId, cancellationToken),
            () => new EntityNotFoundException("Bank connection"));

        await messageBus.PublishAsync(new SyncBankConnectionCommand(connection.Id));
    }
}
