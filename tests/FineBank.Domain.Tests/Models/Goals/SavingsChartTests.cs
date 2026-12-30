using FineBank.Domain.Models.Goals;

namespace FineBank.Domain.Tests.Models.Goals;

[TestFixture]
[TestOf(typeof(SavingsChart))]
public class SavingsChartTests
{
    [Test]
    public void Given_EntriesDuringTheMonth_When_Calculated_Then_EachDayCarriesTheLastRecordedAmount()
    {
        var points = SavingsChart.Calculate(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            [Entry(2026, 3, 5, 100), Entry(2026, 3, 20, 250)],
            []);

        Assert.That(points, Has.Count.EqualTo(31));
        Assert.That(points[0].Current, Is.Zero);
        Assert.That(points[3].Current, Is.Zero);
        Assert.That(points[4].Current, Is.EqualTo(100));
        Assert.That(points[18].Current, Is.EqualTo(100));
        Assert.That(points[19].Current, Is.EqualTo(250));
        Assert.That(points[30].Current, Is.EqualTo(250));
    }

    [Test]
    public void Given_ATodayBeforeMonthEnd_When_Calculated_Then_LaterDaysHaveNoCurrentAmount()
    {
        var points = SavingsChart.Calculate(
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 10), [Entry(2026, 3, 5, 100)], []);

        Assert.That(points[9].Current, Is.EqualTo(100));
        Assert.That(points[10].Current, Is.Null);
        Assert.That(points[30].Current, Is.Null);
    }

    [Test]
    public void Given_EntriesInThePreviousMonth_When_Calculated_Then_TheyAlignByDayOfMonth()
    {
        var points = SavingsChart.Calculate(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            [],
            [Entry(2026, 2, 10, 50)]);

        Assert.That(points[8].Previous, Is.Zero);
        Assert.That(points[9].Previous, Is.EqualTo(50));
        Assert.That(points[27].Previous, Is.EqualTo(50));
    }

    [Test]
    public void Given_APreviousMonthShorterThanTheSelectedMonth_When_Calculated_Then_ExtraDaysHaveNoPreviousAmount()
    {
        var points = SavingsChart.Calculate(
            new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), [], [Entry(2026, 2, 1, 10)]);

        Assert.That(points, Has.Count.EqualTo(31));
        Assert.That(points[27].Previous, Is.EqualTo(10));
        Assert.That(points[28].Previous, Is.Null);
        Assert.That(points[30].Previous, Is.Null);
    }

    [Test]
    public void Given_NoEntries_When_Calculated_Then_EveryElapsedDayIsZero()
    {
        // January and December both have 31 days, so every day lines up with no month-length mismatch.
        var points = SavingsChart.Calculate(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), [], []);

        Assert.That(points.All(x => x.Current == 0 && x.Previous == 0), Is.True);
    }

    private static GoalProgressEntry Entry(int year, int month, int day, decimal amount) =>
        GoalProgressEntry.Create(Guid.NewGuid(), new DateOnly(year, month, day), amount);
}
