using FineBank.Domain.Models.Expenses;
using FineBank.Domain.Models.Transactions;

namespace FineBank.Domain.Tests.Models.Expenses;

[TestFixture]
[TestOf(typeof(CategoryExpenses))]
public class CategoryExpensesTests
{
    private static readonly DateOnly _today = new(2026, 12, 15);

    [Test]
    public void Given_NoExpenses_When_Calculated_Then_AllSixCategoriesAreEmpty()
    {
        var categories = CategoryExpenses.Calculate(_today, []);

        Assert.That(
            categories.Select(x => x.Category),
            Is.EqualTo(new[]
            {
                TransactionCategory.Housing, TransactionCategory.Food, TransactionCategory.Transportation,
                TransactionCategory.Entertainment, TransactionCategory.Shopping, TransactionCategory.Others
            }));
        Assert.That(categories.All(x => x is { Amount: 0, ChangePercentage: null }), Is.True);
    }

    [Test]
    public void Given_Expenses_When_Calculated_Then_TheSameNumberOfDaysIsCompared()
    {
        var food = GetFood(
            _today,
            Expense("2026-12-01", 60),
            Expense("2026-12-15", 55),
            Expense("2026-11-01", 40),
            Expense("2026-11-15", 60),
            Expense("2026-11-16", 1000));

        Assert.That(food.Amount, Is.EqualTo(115));
        Assert.That(food.ChangePercentage, Is.EqualTo(15));
    }

    [Test]
    public void Given_LongerMonthThanLastMonth_When_Calculated_Then_TheWholeLastMonthIsCompared()
    {
        var food = GetFood(new DateOnly(2026, 3, 31), Expense("2026-03-31", 50), Expense("2026-02-28", 100));

        Assert.That(food.ChangePercentage, Is.EqualTo(-50));
    }

    [Test]
    public void Given_NoSpendingLastMonth_When_Calculated_Then_ThereIsNoChange()
    {
        Assert.That(GetFood(_today, Expense("2026-12-01", 60)).ChangePercentage, Is.Null);
    }

    [Test]
    public void Given_ManyExpenses_When_Calculated_Then_TheLatestTwoOfThisMonthAreReturned()
    {
        var food = GetFood(
            _today,
            Expense("2026-12-02", 2),
            Expense("2026-12-09", 9),
            Expense("2026-12-05", 5),
            Expense("2026-11-30", 30));

        Assert.That(food.LatestTransactions.Select(x => x.Amount), Is.EqualTo(new[] { 9, 5 }));
    }

    [Test]
    public void Given_ExpenseOutsideTheSixCategories_When_Calculated_Then_ItBelongsToOthers()
    {
        var categories = CategoryExpenses.Calculate(_today, [Expense("2026-12-01", 25, TransactionCategory.Income)]);

        Assert.That(categories.Single(x => x.Amount == 25).Category, Is.EqualTo(TransactionCategory.Others));
    }

    private static CategoryExpenses GetFood(DateOnly today, params Transaction[] expenses) =>
        CategoryExpenses.Calculate(today, expenses).Single(x => x.Category == TransactionCategory.Food);

    private static Transaction Expense(
        string date, decimal amount, TransactionCategory category = TransactionCategory.Food) =>
        Transaction.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new TransactionDetails("id", DateOnly.Parse(date), "Expense", null, null, amount, "USD", category, false));
}
