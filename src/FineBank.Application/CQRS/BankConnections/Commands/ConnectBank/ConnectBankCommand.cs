namespace FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;

public record ConnectBankCommand(string PublicToken)
{
    public override string ToString() => nameof(ConnectBankCommand);
}
