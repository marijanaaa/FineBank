namespace FineBank.Presentation.WebApi.Api.Users.Requests;

public record ChangePasswordRequestDto(string? OldPassword, string? NewPassword);
