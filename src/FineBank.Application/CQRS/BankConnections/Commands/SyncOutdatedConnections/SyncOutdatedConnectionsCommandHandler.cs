using FineBank.Application.CQRS.BankConnections.Commands.SyncBankConnection;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.BankConnections.Repositories;

using Wolverine;

namespace FineBank.Application.CQRS.BankConnections.Commands.SyncOutdatedConnections;

public class SyncOutdatedConnectionsCommandHandler(
    IBankConnectionRepository connectionRepository,
    IMessageBus messageBus,
    TimeProvider timeProvider)
{
    public async Task Handle(SyncOutdatedConnectionsCommand command, CancellationToken cancellationToken)
    {
        var updatedBefore = timeProvider.GetUtcNow() - BankConnection.UpdateInterval;
        var ids = await connectionRepository.GetOutdatedIdsAsync(command.UserId, updatedBefore, cancellationToken);

        foreach (var id in ids)
            await messageBus.PublishAsync(new SyncBankConnectionCommand(id));
    }
}
