using FineBank.Domain.Models.Users;

using FluentValidation;

namespace FineBank.Application.CQRS.Users.Common;

internal static class UserValidationRules
{
    private const int MaximumEmailLength = 254;

    private const int MaximumNameLength = 100;

    private const int MinimumUsernameLength = 3;

    private const int MaximumUsernameLength = 30;

    private const int MaximumPhoneNumberLength = 20;

    public static void ValidEmail<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email address is required.")
            .MaximumLength(MaximumEmailLength).WithMessage($"Email address must be at most {MaximumEmailLength} characters long.")
            .EmailAddress().WithMessage("Email address is not valid.");

    public static void ValidNewPassword<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(PasswordRules.MinimumLength)
            .WithMessage($"Password must be at least {PasswordRules.MinimumLength} characters long.")
            .MaximumLength(PasswordRules.MaximumLength)
            .WithMessage($"Password must be at most {PasswordRules.MaximumLength} characters long.");

    public static void ValidFullName<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(MaximumNameLength).WithMessage($"Name must be at most {MaximumNameLength} characters long.");

    public static void ValidUsername<T>(this IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Username is required.")
            .MinimumLength(MinimumUsernameLength)
            .WithMessage($"Username must be at least {MinimumUsernameLength} characters long.")
            .MaximumLength(MaximumUsernameLength)
            .WithMessage($"Username must be at most {MaximumUsernameLength} characters long.")
            .Matches("^[a-zA-Z0-9._-]+$")
            .WithMessage("Username may only contain letters, numbers, dots, underscores and hyphens.");

    public static void ValidPhoneNumber<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.MaximumLength(MaximumPhoneNumberLength)
            .WithMessage($"Phone number must be at most {MaximumPhoneNumberLength} characters long.");
}
