using FineBank.Domain.Models.Accounts;

using FluentValidation;

namespace FineBank.Application.CQRS.Accounts.Commands.ChangeBranchName;

public class ChangeBranchNameCommandValidator : AbstractValidator<ChangeBranchNameCommand>
{
    public ChangeBranchNameCommandValidator() =>
        RuleFor(x => x.BranchName)
            .MaximumLength(Account.BranchNameMaximumLength)
            .WithMessage($"Branch name must be at most {Account.BranchNameMaximumLength} characters long.");
}
