using FineBank.Domain.Models.Expenses;

namespace FineBank.Domain.Tests.Models.Expenses;

[TestFixture]
[TestOf(typeof(ExpenseComparison))]
public class ExpenseComparisonTests
{
    private static readonly DateOnly _longAgo = new(2020, 1, 1);

    [TestCase("2026-12-27")]
    [TestCase("2026-12-30")]
    [TestCase("2027-01-02")]
    public void Given_AnyDayOfAWeek_When_ComparedWeekly_Then_TheWeekStartsOnSunday(string today)
    {
        var points = ExpenseComparison.Calculate(ComparisonPeriod.Weekly, DateOnly.Parse(today), _longAgo, []);

        Assert.That(points, Has.Count.EqualTo(7));
        Assert.That(points[0].StartDate, Is.EqualTo(new DateOnly(2026, 12, 27)));
        Assert.That(points[6].StartDate, Is.EqualTo(new DateOnly(2027, 1, 2)));
        Assert.That(
            ExpenseComparison.GetFirstDate(ComparisonPeriod.Weekly, DateOnly.Parse(today)),
            Is.EqualTo(new DateOnly(2026, 12, 20)));
    }

    [Test]
    public void Given_Expenses_When_ComparedWeekly_Then_EachDayIsNextToTheSameDayOfLastWeek()
    {
        var points = ExpenseComparison.Calculate(
            ComparisonPeriod.Weekly,
            new DateOnly(2026, 12, 29),
            _longAgo,
            [Expense(2026, 12, 19, 1000), Expense(2026, 12, 21, 5), Expense(2026, 12, 28, 20), Expense(2026, 12, 31, 7)]);

        Assert.That(points[0], Is.EqualTo(new ExpenseComparisonPoint(new DateOnly(2026, 12, 27), 0, 0)));
        Assert.That(points[1], Is.EqualTo(new ExpenseComparisonPoint(new DateOnly(2026, 12, 28), 20, 5)));
        Assert.That(points[3], Is.EqualTo(new ExpenseComparisonPoint(new DateOnly(2026, 12, 30), null, 0)));
    }

    [Test]
    public void Given_Expenses_When_ComparedMonthly_Then_EachMonthIsNextToTheSameMonthOfLastYear()
    {
        var today = new DateOnly(2028, 3, 10);

        var points = ExpenseComparison.Calculate(
            ComparisonPeriod.Monthly,
            today,
            _longAgo,
            [
                Expense(2027, 2, 1, 1), Expense(2027, 2, 28, 2), Expense(2027, 3, 1, 4),
                Expense(2028, 2, 1, 10), Expense(2028, 2, 29, 20), Expense(2028, 3, 1, 40)
            ]);

        Assert.That(points, Has.Count.EqualTo(12));
        Assert.That(points[1], Is.EqualTo(new ExpenseComparisonPoint(new DateOnly(2028, 2, 1), 30, 3)));
        Assert.That(points[2], Is.EqualTo(new ExpenseComparisonPoint(new DateOnly(2028, 3, 1), 40, 4)));
        Assert.That(points[3].Current, Is.Null);
        Assert.That(
            ExpenseComparison.GetFirstDate(ComparisonPeriod.Monthly, today), Is.EqualTo(new DateOnly(2027, 1, 1)));
    }

    [Test]
    public void Given_ShortHistory_When_Compared_Then_MonthsBeforeTheFirstTransactionHaveNoAmount()
    {
        var points = ExpenseComparison.Calculate(
            ComparisonPeriod.Monthly, new DateOnly(2026, 12, 30), new DateOnly(2025, 3, 31), []);

        Assert.That(points[1].Previous, Is.Null);
        Assert.That(points[2].Previous, Is.Zero);
    }

    [Test]
    public void Given_NoTransactions_When_Compared_Then_NoAmountsAreReturned()
    {
        var points = ExpenseComparison.Calculate(ComparisonPeriod.Weekly, new DateOnly(2026, 12, 30), null, []);

        Assert.That(points.All(x => x is { Current: null, Previous: null }), Is.True);
    }

    private static DailyExpense Expense(int year, int month, int day, decimal amount) =>
        new(new DateOnly(year, month, day), amount);
}
