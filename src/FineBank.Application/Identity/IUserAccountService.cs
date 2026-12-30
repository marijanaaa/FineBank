using FineBank.Domain.Models.Users;

namespace FineBank.Application.Identity;

public interface IUserAccountService
{
    Task<User> CreateAsync(
        string fullName,
        string email,
        string password,
        DateTimeOffset termsAcceptedAt,
        CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<User?> VerifyPasswordAsync(string email, string password, CancellationToken cancellationToken);

    Task<User> UpdateProfileAsync(
        Guid userId, string fullName, string username, string? phoneNumber, CancellationToken cancellationToken);

    Task<User> UpdateProfilePictureAsync(Guid userId, string? profilePictureUrl, CancellationToken cancellationToken);

    Task ChangePasswordAsync(Guid userId, string oldPassword, string newPassword, CancellationToken cancellationToken);

    Task<(string Email, string Token)?> CreatePasswordResetTokenAsync(string email, CancellationToken cancellationToken);

    Task<Guid?> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken);
}
