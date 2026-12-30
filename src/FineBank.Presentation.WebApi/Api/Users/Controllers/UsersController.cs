using FineBank.Application.CQRS.Users.Commands.ChangePassword;
using FineBank.Application.CQRS.Users.Commands.UpdateProfile;
using FineBank.Application.CQRS.Users.Commands.UpdateProfilePicture;
using FineBank.Application.CQRS.Users.Queries.GetCurrentUser;
using FineBank.Application.CQRS.Users.Responses;
using FineBank.Presentation.WebApi.Api.Users.Requests;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Users.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(IMessageBus messageBus) : ControllerBase
{
    private const long MaximumPhotoSizeBytes = 2 * 1024 * 1024;

    private static readonly string[] _allowedPhotoContentTypes = ["image/png", "image/jpeg", "image/webp"];

    [HttpGet("me")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<UserResponseDto>(new GetCurrentUserQuery(), cancellationToken));

    [HttpPatch("me")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequestDto request, CancellationToken cancellationToken)
    {
        var command = new UpdateProfileCommand(request.FullName ?? "", request.Username ?? "", request.PhoneNumber);
        return Ok(await messageBus.InvokeAsync<UserResponseDto>(command, cancellationToken));
    }

    [HttpPut("me/picture")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateProfilePicture(IFormFile? photo, CancellationToken cancellationToken)
    {
        if (photo is null || photo.Length == 0 || photo.Length > MaximumPhotoSizeBytes
            || !_allowedPhotoContentTypes.Contains(photo.ContentType))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Photo must be a PNG, JPEG or WEBP image of at most 2 MB.",
            });
        }

        await using var stream = new MemoryStream();
        await photo.CopyToAsync(stream, cancellationToken);
        var dataUrl = $"data:{photo.ContentType};base64,{Convert.ToBase64String(stream.ToArray())}";

        var command = new UpdateProfilePictureCommand(dataUrl);
        return Ok(await messageBus.InvokeAsync<UserResponseDto>(command, cancellationToken));
    }

    [HttpDelete("me/picture")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveProfilePicture(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<UserResponseDto>(new UpdateProfilePictureCommand(null), cancellationToken));

    [HttpPost("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        var command = new ChangePasswordCommand(request.OldPassword ?? "", request.NewPassword ?? "");
        await messageBus.InvokeAsync(command, cancellationToken);
        return NoContent();
    }
}
