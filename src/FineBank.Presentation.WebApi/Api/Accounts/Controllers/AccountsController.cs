using FineBank.Application.CQRS.Accounts.Commands.ChangeBranchName;
using FineBank.Application.CQRS.Accounts.Commands.RemoveAccount;
using FineBank.Application.CQRS.Accounts.Queries.GetAccount;
using FineBank.Application.CQRS.Accounts.Queries.GetAccounts;
using FineBank.Application.CQRS.Accounts.Responses;
using FineBank.Application.CQRS.Transactions.Queries.GetTransactions;
using FineBank.Application.CQRS.Transactions.Responses;
using FineBank.Domain.Models.Transactions;
using FineBank.Presentation.WebApi.Api.Accounts.Requests;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Accounts.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<AccountsResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<AccountsResponseDto>(new GetAccountsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AccountResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<AccountResponseDto>(new GetAccountQuery(id), cancellationToken));

    [HttpGet("{id:guid}/transactions")]
    [ProducesResponseType<TransactionPageResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactions(
        Guid id,
        CancellationToken cancellationToken,
        string? cursor = null,
        int limit = GetTransactionsQuery.DefaultLimit) =>
        Ok(await messageBus.InvokeAsync<TransactionPageResponseDto>(
            new GetTransactionsQuery(id, TransactionFilter.All, cursor, limit), cancellationToken));

    /// <summary>Changes the branch name. Data from the bank cannot be changed.</summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Change(
        Guid id, ChangeAccountRequestDto request, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new ChangeBranchNameCommand(id, request.BranchName), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new RemoveAccountCommand(id), cancellationToken);
        return NoContent();
    }
}
