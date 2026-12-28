using FineBank.Application.CQRS.Users.Queries.GetCurrentUser;
using FineBank.Application.CQRS.Users.Responses;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Users.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<UserResponseDto>(new GetCurrentUserQuery(), cancellationToken));
}
