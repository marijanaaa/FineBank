using FineBank.Application.CQRS.BankConnections.Commands.ConnectSandboxBank;
using FineBank.Application.CQRS.BankConnections.Commands.ExpireSandboxLogin;
using FineBank.Application.CQRS.BankConnections.Responses;

using Wolverine;

namespace FineBank.Presentation.WebApi.Development;

public static class SandboxBankEndpoints
{
    private const string DefaultUsername = "user_transactions_dynamic";

    public static void MapSandboxBank(this WebApplication app)
    {
        var group = app.MapGroup("/api/dev/bank-connections").WithTags("Development");

        group.MapPost("", ConnectAsync)
            .WithSummary("Connects a Plaid test bank without the Plaid Link window.")
            .Produces<ConnectBankResponseDto>();
        group.MapPost("{id:guid}/expire", ExpireAsync)
            .WithSummary("Expires the bank login, so that the next update asks the user to reconnect.")
            .Produces(StatusCodes.Status204NoContent);
    }

    private static async Task<IResult> ConnectAsync(
        IMessageBus messageBus, CancellationToken cancellationToken, string username = DefaultUsername) =>
        Results.Ok(await messageBus.InvokeAsync<ConnectBankResponseDto>(
            new ConnectSandboxBankCommand(username), cancellationToken));

    private static async Task<IResult> ExpireAsync(
        Guid id, IMessageBus messageBus, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new ExpireSandboxLoginCommand(id), cancellationToken);
        return Results.NoContent();
    }
}
