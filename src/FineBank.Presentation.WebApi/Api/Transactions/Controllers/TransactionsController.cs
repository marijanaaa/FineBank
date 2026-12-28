using FineBank.Application.CQRS.Transactions.Queries.GetTransactions;
using FineBank.Application.CQRS.Transactions.Responses;
using FineBank.Domain.Models.Transactions;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Transactions.Controllers;

[ApiController]
[Route("api/transactions")]
public class TransactionsController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<TransactionPageResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken,
        TransactionFilter type = TransactionFilter.All,
        string? cursor = null,
        int limit = GetTransactionsQuery.DefaultLimit) =>
        Ok(await messageBus.InvokeAsync<TransactionPageResponseDto>(
            new GetTransactionsQuery(null, type, cursor, limit), cancellationToken));
}
