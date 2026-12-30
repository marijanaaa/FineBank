namespace FineBank.Application.CQRS.BankConnections.Commands.SyncOutdatedConnections;

public record SyncOutdatedConnectionsCommand(Guid? UserId = null);
