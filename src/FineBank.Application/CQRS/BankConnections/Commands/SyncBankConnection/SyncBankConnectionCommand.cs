namespace FineBank.Application.CQRS.BankConnections.Commands.SyncBankConnection;

public record SyncBankConnectionCommand(Guid ConnectionId, int Attempt = 1);
