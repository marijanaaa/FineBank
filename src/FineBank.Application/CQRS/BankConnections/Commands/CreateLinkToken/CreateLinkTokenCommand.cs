namespace FineBank.Application.CQRS.BankConnections.Commands.CreateLinkToken;

/// <param name="ReconnectId">The connection to renew, or empty to connect a new bank.</param>
public record CreateLinkTokenCommand(Guid? ReconnectId = null);
