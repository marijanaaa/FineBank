using FineBank.Application.CQRS.Bills.Queries.GetBills;
using FineBank.Application.CQRS.Bills.Responses;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Bills.Controllers;

[ApiController]
[Route("api/bills")]
public class BillsController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BillResponseDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<IReadOnlyList<BillResponseDto>>(new GetBillsQuery(), cancellationToken));
}
