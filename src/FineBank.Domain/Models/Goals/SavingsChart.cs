namespace FineBank.Domain.Models.Goals;

public static class SavingsChart
{
    public static IReadOnlyList<SavingsChartPoint> Calculate(
        DateOnly month,
        DateOnly today,
        IReadOnlyCollection<GoalProgressEntry> currentMonthEntries,
        IReadOnlyCollection<GoalProgressEntry> previousMonthEntries)
    {
        var previousMonth = month.AddMonths(-1);
        var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
        var daysInPreviousMonth = DateTime.DaysInMonth(previousMonth.Year, previousMonth.Month);

        var currentByDay = currentMonthEntries.ToDictionary(x => x.Date.Day, x => x.Amount);
        var previousByDay = previousMonthEntries.ToDictionary(x => x.Date.Day, x => x.Amount);

        var currentCarry = 0m;
        var previousCarry = 0m;
        var points = new List<SavingsChartPoint>(daysInMonth);

        for (var day = 1; day <= daysInMonth; day++)
        {
            var date = new DateOnly(month.Year, month.Month, day);

            if (currentByDay.TryGetValue(day, out var currentAmount))
                currentCarry = currentAmount;
            var current = date <= today ? currentCarry : (decimal?)null;

            decimal? previous = null;
            if (day <= daysInPreviousMonth)
            {
                if (previousByDay.TryGetValue(day, out var previousAmount))
                    previousCarry = previousAmount;
                previous = previousCarry;
            }

            points.Add(new SavingsChartPoint(date, current, previous));
        }

        return points;
    }
}
