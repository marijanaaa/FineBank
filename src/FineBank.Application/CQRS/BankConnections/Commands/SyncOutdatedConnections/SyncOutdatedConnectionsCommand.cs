namespace FineBank.Application.CQRS.BankConnections.Commands.SyncOutdatedConnections;

/// <param name="UserId">The user whose connections are checked, or empty for all users.</param>
public record SyncOutdatedConnectionsCommand(Guid? UserId = null);
