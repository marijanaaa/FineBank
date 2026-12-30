using FluentValidation;

namespace FineBank.Application.CQRS.Goals.Queries.GetSavingsChart;

public class GetSavingsChartQueryValidator : AbstractValidator<GetSavingsChartQuery>
{
    public GetSavingsChartQueryValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.Today)
            .Must(x => x is not { } today || Math.Abs(today.DayNumber - timeProvider.GetUtcToday().DayNumber) <= 1)
            .WithMessage("Today must be the current date in your time zone.");

        RuleFor(x => x.Month)
            .Must(x => x.Day == 1)
            .WithMessage("Month must be the first day of a month.");
    }
}
