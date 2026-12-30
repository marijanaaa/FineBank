using FineBank.Application.CQRS.Users.Common;

using FluentValidation;

namespace FineBank.Application.CQRS.Users.Commands.UpdateProfile;

public class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Username).ValidUsername();
        RuleFor(x => x.PhoneNumber).ValidPhoneNumber();
    }
}
