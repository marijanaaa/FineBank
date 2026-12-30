namespace FineBank.Domain.Models.Expenses;

public static class ExpenseComparison
{
    private const int DaysInWeek = 7;

    private const int MonthsInYear = 12;

    public static DateOnly GetFirstDate(ComparisonPeriod period, DateOnly today) =>
        GetIntervals(period, today)[0].PreviousStart;

    public static IReadOnlyList<ExpenseComparisonPoint> Calculate(
        ComparisonPeriod period,
        DateOnly today,
        DateOnly? firstTransactionDate,
        IReadOnlyCollection<DailyExpense> expenses)
    {
        return GetIntervals(period, today)
            .Select(x => new ExpenseComparisonPoint(
                x.Start, Sum(x.Start, x.End), Sum(x.PreviousStart, x.PreviousEnd)))
            .ToList();

        decimal? Sum(DateOnly start, DateOnly end)
        {
            var hasData = start <= today && end > firstTransactionDate;
            return hasData ? expenses.Where(x => x.Date >= start && x.Date < end).Sum(x => x.Amount) : null;
        }
    }

    private static List<Interval> GetIntervals(ComparisonPeriod period, DateOnly today)
    {
        if (period == ComparisonPeriod.Weekly)
        {
            var sunday = today.AddDays(-(int)today.DayOfWeek);
            return Enumerable.Range(0, DaysInWeek)
                .Select(x => sunday.AddDays(x))
                .Select(x => new Interval(
                    x, x.AddDays(1), x.AddDays(-DaysInWeek), x.AddDays(1 - DaysInWeek)))
                .ToList();
        }

        var january = new DateOnly(today.Year, 1, 1);
        return Enumerable.Range(0, MonthsInYear)
            .Select(x => january.AddMonths(x))
            .Select(x => new Interval(
                x, x.AddMonths(1), x.AddMonths(-MonthsInYear), x.AddMonths(1 - MonthsInYear)))
            .ToList();
    }

    private record Interval(DateOnly Start, DateOnly End, DateOnly PreviousStart, DateOnly PreviousEnd);
}
