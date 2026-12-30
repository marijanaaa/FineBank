using FineBank.Domain.Models.Transactions;

using FluentValidation;

namespace FineBank.Application.CQRS.Goals.Commands.SetCategoryLimit;

public class SetCategoryLimitCommandValidator : AbstractValidator<SetCategoryLimitCommand>
{
    public SetCategoryLimitCommandValidator()
    {
        RuleFor(x => x.Category).Must(x => SpendingCategories.All.Contains(x))
            .WithMessage("Category must be one of the spending categories.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Limit must be greater than 0.");
    }
}
