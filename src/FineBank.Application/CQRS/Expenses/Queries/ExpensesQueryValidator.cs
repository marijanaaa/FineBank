using FluentValidation;

namespace FineBank.Application.CQRS.Expenses.Queries;

public abstract class ExpensesQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : IExpensesQuery
{
    protected ExpensesQueryValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.Today)
            .Must(x => x is not { } today || IsTodaySomewhere(today, timeProvider))
            .WithMessage("Today must be the current date in your time zone.");
    }

    private static bool IsTodaySomewhere(DateOnly today, TimeProvider timeProvider) =>
        Math.Abs(today.DayNumber - timeProvider.GetUtcToday().DayNumber) <= 1;
}
