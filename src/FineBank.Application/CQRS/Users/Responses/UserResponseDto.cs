using FineBank.Domain.Models.Users;

namespace FineBank.Application.CQRS.Users.Responses;

public record UserResponseDto(
    Guid Id,
    string FullName,
    string Email,
    string Username,
    string? PhoneNumber,
    string? ProfilePictureUrl)
{
    public static UserResponseDto FromDomain(User user) =>
        new(user.Id, user.FullName, user.Email, user.Username, user.PhoneNumber, user.ProfilePictureUrl);
}
