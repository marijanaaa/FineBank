using FineBank.Application.CQRS.Users.Commands.LogIn;
using FineBank.Application.CQRS.Users.Commands.LogOut;
using FineBank.Application.CQRS.Users.Commands.RegisterUser;
using FineBank.Application.CQRS.Users.Commands.RequestPasswordReset;
using FineBank.Application.CQRS.Users.Commands.ResetPassword;
using FineBank.Application.CQRS.Users.Responses;
using FineBank.Presentation.WebApi.Api.Auth.Requests;
using FineBank.Presentation.WebApi.Authentication;
using FineBank.Presentation.WebApi.Configurations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IMessageBus messageBus) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.AccountRequestsPolicy)]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequestDto request, CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(request.FullName ?? "", request.Email ?? "", request.Password ?? "");
        var user = await messageBus.InvokeAsync<UserResponseDto>(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.LoginAttemptsPolicy)]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogIn(LogInRequestDto request, CancellationToken cancellationToken)
    {
        var command = new LogInCommand(request.Email ?? "", request.Password ?? "", request.KeepSignedIn);
        var result = await messageBus.InvokeAsync<LogInResult>(command, cancellationToken);
        await HttpContext.SignInToSessionAsync(result.User.Id, result.SessionId, request.KeepSignedIn);
        return Ok(result.User);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogOut(CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new LogOutCommand(), cancellationToken);
        await HttpContext.SignOutOfSessionAsync();
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.AccountRequestsPolicy)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new RequestPasswordResetCommand(request.Email ?? ""), cancellationToken);
        return Accepted();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.AccountRequestsPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        var command = new ResetPasswordCommand(request.Email ?? "", request.Token ?? "", request.NewPassword ?? "");
        await messageBus.InvokeAsync(command, cancellationToken);
        return NoContent();
    }
}
