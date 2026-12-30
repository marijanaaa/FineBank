using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Users;
using FineBank.Infrastructure.DAL.PostgreSql.Entities;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace FineBank.Infrastructure.DAL.PostgreSql.Identity;

public class UserAccountService(UserManager<UserEntity> userManager) : IUserAccountService
{
    private static readonly string _unusedHash =
        new PasswordHasher<UserEntity>().HashPassword(null!, Guid.NewGuid().ToString());

    public async Task<User> CreateAsync(
        string fullName,
        string email,
        string password,
        DateTimeOffset termsAcceptedAt,
        CancellationToken cancellationToken)
    {
        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = email,
            UserName = email,
            TermsAcceptedAt = termsAcceptedAt
        };

        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            result = IdentityResult.Failed(userManager.ErrorDescriber.DuplicateEmail(email));
        }

        Throw.On(
            () => result.Errors.Any(x => x.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName)),
            () => new EmailAlreadyRegisteredException());

        EnsureSucceeded(result);
        return user.ToDomain();
    }

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        (await userManager.FindByIdAsync(userId.ToString()))?.ToDomain();

    public async Task<User?> VerifyPasswordAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            userManager.PasswordHasher.VerifyHashedPassword(user!, _unusedHash, password);
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return user.ToDomain();
    }

    public async Task<User> UpdateProfileAsync(
        Guid userId, string fullName, string username, string? phoneNumber, CancellationToken cancellationToken)
    {
        var user = Throw.OnNull(await userManager.FindByIdAsync(userId.ToString()), () => new EntityNotFoundException("User"));

        user.FullName = fullName;
        user.PhoneNumber = phoneNumber;

        IdentityResult result;
        try
        {
            result = await userManager.SetUserNameAsync(user, username);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            result = IdentityResult.Failed(userManager.ErrorDescriber.DuplicateUserName(username));
        }

        Throw.On(
            () => result.Errors.Any(x => x.Code is nameof(IdentityErrorDescriber.DuplicateUserName)),
            () => new UsernameAlreadyTakenException());

        EnsureSucceeded(result);
        return user.ToDomain();
    }

    public async Task<User> UpdateProfilePictureAsync(
        Guid userId, string? profilePictureUrl, CancellationToken cancellationToken)
    {
        var user = Throw.OnNull(await userManager.FindByIdAsync(userId.ToString()), () => new EntityNotFoundException("User"));

        user.ProfilePictureUrl = profilePictureUrl;
        EnsureSucceeded(await userManager.UpdateAsync(user));

        return user.ToDomain();
    }

    public async Task ChangePasswordAsync(
        Guid userId, string oldPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = Throw.OnNull(await userManager.FindByIdAsync(userId.ToString()), () => new EntityNotFoundException("User"));

        var result = await userManager.ChangePasswordAsync(user, oldPassword, newPassword);
        Throw.On(
            () => result.Errors.Any(x => x.Code is nameof(IdentityErrorDescriber.PasswordMismatch)),
            () => new IncorrectPasswordException());

        EnsureSucceeded(result);
    }

    public async Task<(string Email, string Token)?> CreatePasswordResetTokenAsync(
        string email, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            return null;

        return (user.Email!, await userManager.GeneratePasswordResetTokenAsync(user));
    }

    public async Task<Guid?> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            return null;

        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Errors.Any(x => x.Code is nameof(IdentityErrorDescriber.InvalidToken)
                or nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            return null;

        EnsureSucceeded(result);

        EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, null));
        EnsureSucceeded(await userManager.ResetAccessFailedCountAsync(user));
        return user.Id;
    }

    private static void EnsureSucceeded(IdentityResult result) =>
        Throw.On(
            () => !result.Succeeded,
            () => new UserAccountOperationFailedException(result.Errors.Select(x => x.Code)));
}
