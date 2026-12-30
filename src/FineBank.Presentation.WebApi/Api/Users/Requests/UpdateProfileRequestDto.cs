namespace FineBank.Presentation.WebApi.Api.Users.Requests;

public record UpdateProfileRequestDto(string? FullName, string? Username, string? PhoneNumber);
