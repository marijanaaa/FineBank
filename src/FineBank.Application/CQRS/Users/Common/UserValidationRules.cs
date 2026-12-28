using FineBank.Domain.Models.Users;

using FluentValidation;

namespace FineBank.Application.CQRS.Users.Common;

internal static class UserValidationRules
{
    private const int MaximumEmailLength = 254;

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
}
