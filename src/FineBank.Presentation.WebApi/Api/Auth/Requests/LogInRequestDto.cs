namespace FineBank.Presentation.WebApi.Api.Auth.Requests;

public record LogInRequestDto(string? Email, string? Password, bool KeepSignedIn = false);
