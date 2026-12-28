using FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;
using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.BankConnections.Repositories;

using Wolverine;

namespace FineBank.Presentation.WebApi.Development;

/// <summary>
/// Endpoints for trying bank connections without a frontend. They exist only where Swagger is turned on.
/// </summary>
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
        ISandboxBank sandboxBank,
        IMessageBus messageBus,
        CancellationToken cancellationToken,
        string username = DefaultUsername)
    {
        var publicToken = await sandboxBank.CreatePublicTokenAsync(username, cancellationToken);
        return Results.Ok(await messageBus.InvokeAsync<ConnectBankResponseDto>(
            new ConnectBankCommand(publicToken), cancellationToken));
    }

    private static async Task<IResult> ExpireAsync(
        Guid id,
        IBankConnectionRepository connectionRepository,
        IAccessTokenProtector accessTokenProtector,
        ISandboxBank sandboxBank,
        ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        var connection = Throw.OnNull(
            await connectionRepository.GetForUserAsync(currentUser.UserId, id, cancellationToken),
            () => new EntityNotFoundException("Bank connection"));

        await sandboxBank.ExpireLoginAsync(
            accessTokenProtector.Decrypt(connection.EncryptedAccessToken), cancellationToken);
        return Results.NoContent();
    }
}
