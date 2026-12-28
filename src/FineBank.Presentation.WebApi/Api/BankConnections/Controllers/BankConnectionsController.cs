using FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;
using FineBank.Application.CQRS.BankConnections.Commands.CreateLinkToken;
using FineBank.Application.CQRS.BankConnections.Commands.RequestBankUpdate;
using FineBank.Application.CQRS.BankConnections.Queries.GetBankConnections;
using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Presentation.WebApi.Api.BankConnections.Requests;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.BankConnections.Controllers;

[ApiController]
[Route("api/bank-connections")]
public class BankConnectionsController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BankConnectionResponseDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<IReadOnlyList<BankConnectionResponseDto>>(
            new GetBankConnectionsQuery(), cancellationToken));

    [HttpPost("link-token")]
    [ProducesResponseType<LinkTokenResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> CreateLinkToken(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<LinkTokenResponseDto>(new CreateLinkTokenCommand(), cancellationToken));

    [HttpPost]
    [ProducesResponseType<ConnectBankResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Connect(ConnectBankRequestDto request, CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<ConnectBankResponseDto>(
            new ConnectBankCommand(request.PublicToken ?? ""), cancellationToken));

    [HttpPost("{id:guid}/link-token")]
    [ProducesResponseType<LinkTokenResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> CreateReconnectLinkToken(Guid id, CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<LinkTokenResponseDto>(new CreateLinkTokenCommand(id), cancellationToken));

    /// <summary>Starts an update in the background. Also call it after the user has reconnected the bank.</summary>
    [HttpPost("{id:guid}/sync")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Sync(Guid id, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new RequestBankUpdateCommand(id), cancellationToken);
        return Accepted();
    }
}
