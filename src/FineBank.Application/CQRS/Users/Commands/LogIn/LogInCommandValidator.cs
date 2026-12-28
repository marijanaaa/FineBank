using FineBank.Domain.Models.Users;

using FluentValidation;

namespace FineBank.Application.CQRS.Users.Commands.LogIn;

public class LogInCommandValidator : AbstractValidator<LogInCommand>
{
    public LogInCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email address is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MaximumLength(PasswordRules.MaximumLength)
            .WithMessage($"Password must be at most {PasswordRules.MaximumLength} characters long.");
    }
}
