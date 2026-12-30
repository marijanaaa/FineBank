using FineBank.Application.CQRS.Search.Queries.GetSearchResults;
using FineBank.Application.CQRS.Search.Responses;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Search.Controllers;

[ApiController]
[Route("api/search")]
public class SearchController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SearchResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery(Name = "q")] string? q, CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<SearchResponseDto>(new GetSearchResultsQuery(q ?? string.Empty), cancellationToken));
}
