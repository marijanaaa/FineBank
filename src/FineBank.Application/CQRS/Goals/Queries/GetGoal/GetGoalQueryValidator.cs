using FluentValidation;

namespace FineBank.Application.CQRS.Goals.Queries.GetGoal;

public class GetGoalQueryValidator : AbstractValidator<GetGoalQuery>
{
    public GetGoalQueryValidator(TimeProvider timeProvider) =>
        RuleFor(x => x.Today)
            .Must(x => x is not { } today || Math.Abs(today.DayNumber - timeProvider.GetUtcToday().DayNumber) <= 1)
            .WithMessage("Today must be the current date in your time zone.");
}
