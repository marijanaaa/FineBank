namespace FineBank.Domain.Models.Users;

public record User(
    Guid Id,
    string FullName,
    string Email,
    string Username,
    string? PhoneNumber,
    string? ProfilePictureUrl);
