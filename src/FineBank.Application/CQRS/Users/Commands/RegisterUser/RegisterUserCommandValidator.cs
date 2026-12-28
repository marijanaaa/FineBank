using FineBank.Application.CQRS.Users.Common;

using FluentValidation;

namespace FineBank.Application.CQRS.Users.Commands.RegisterUser;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    private const int MaximumNameLength = 100;

    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(MaximumNameLength).WithMessage($"Name must be at most {MaximumNameLength} characters long.");

        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).ValidNewPassword();
    }
}
