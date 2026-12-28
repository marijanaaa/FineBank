namespace FineBank.Presentation.WebApi.Api.Auth.Requests;

public record RegisterRequestDto(string? FullName, string? Email, string? Password);
