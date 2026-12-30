using FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;
using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Application.OpenBanking;

using Wolverine;

namespace FineBank.Application.CQRS.BankConnections.Commands.ConnectSandboxBank;

public class ConnectSandboxBankCommandHandler(ISandboxBank sandboxBank, IMessageBus messageBus)
{
    public async Task<ConnectBankResponseDto> Handle(
        ConnectSandboxBankCommand command, CancellationToken cancellationToken)
    {
        var publicToken = await sandboxBank.CreatePublicTokenAsync(command.Username, cancellationToken);
        return await messageBus.InvokeAsync<ConnectBankResponseDto>(
            new ConnectBankCommand(publicToken), cancellationToken);
    }
}
