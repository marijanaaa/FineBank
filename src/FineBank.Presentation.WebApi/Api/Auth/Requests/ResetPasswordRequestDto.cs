namespace FineBank.Presentation.WebApi.Api.Auth.Requests;

public record ResetPasswordRequestDto(string? Email, string? Token, string? NewPassword);
