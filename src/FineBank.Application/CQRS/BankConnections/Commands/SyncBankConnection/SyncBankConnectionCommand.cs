namespace FineBank.Application.CQRS.BankConnections.Commands.SyncBankConnection;

/// <param name="Attempt">Counts the updates that wait for the bank to prepare the history.</param>
public record SyncBankConnectionCommand(Guid ConnectionId, int Attempt = 1);
