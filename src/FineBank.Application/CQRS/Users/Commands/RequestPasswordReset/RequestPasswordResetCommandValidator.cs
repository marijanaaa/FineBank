using FineBank.Application.CQRS.Users.Common;

using FluentValidation;

namespace FineBank.Application.CQRS.Users.Commands.RequestPasswordReset;

public class RequestPasswordResetCommandValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetCommandValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
    }
}
