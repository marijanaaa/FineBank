namespace FineBank.Application.CQRS.BankConnections.Commands.CreateLinkToken;

public record CreateLinkTokenCommand(Guid? ReconnectId = null);
