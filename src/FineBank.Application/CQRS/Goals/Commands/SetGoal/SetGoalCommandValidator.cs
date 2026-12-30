using FluentValidation;

namespace FineBank.Application.CQRS.Goals.Commands.SetGoal;

public class SetGoalCommandValidator : AbstractValidator<SetGoalCommand>
{
    public SetGoalCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.TargetAmount).GreaterThan(0).WithMessage("Target amount must be greater than 0.");
        RuleFor(x => x.PresentAmount).GreaterThanOrEqualTo(0).WithMessage("Present amount cannot be negative.");
        RuleFor(x => x.Today)
            .Must(x => x is not { } today || Math.Abs(today.DayNumber - timeProvider.GetUtcToday().DayNumber) <= 1)
            .WithMessage("Today must be the current date in your time zone.");
    }
}
