using FineBank.Domain.Models.Transactions;

namespace FineBank.Domain.Models.Expenses;

public record CategoryExpenses(
    TransactionCategory Category,
    decimal Amount,
    decimal? ChangePercentage,
    IReadOnlyList<Transaction> LatestTransactions)
{
    private const int LatestTransactionCount = 2;

    private static readonly TransactionCategory[] _categories =
    [
        TransactionCategory.Housing,
        TransactionCategory.Food,
        TransactionCategory.Transportation,
        TransactionCategory.Entertainment,
        TransactionCategory.Shopping,
        TransactionCategory.Others
    ];

    public static DateOnly GetFirstDate(DateOnly today) => GetMonthStart(today).AddMonths(-1);

    public static IReadOnlyList<CategoryExpenses> Calculate(DateOnly today, IEnumerable<Transaction> expenses)
    {
        var monthStart = GetMonthStart(today);
        var sameDayLastMonth = today.AddMonths(-1);
        var expensesByCategory = expenses.ToLookup(x => GetExpenseCategory(x.Category));

        return _categories.Select(Create).ToList();

        CategoryExpenses Create(TransactionCategory category)
        {
            var current = expensesByCategory[category].Where(x => x.Date >= monthStart && x.Date <= today).ToList();
            var amount = current.Sum(x => x.Amount);
            var previousAmount = expensesByCategory[category]
                .Where(x => x.Date >= GetFirstDate(today) && x.Date <= sameDayLastMonth)
                .Sum(x => x.Amount);

            return new CategoryExpenses(
                category,
                amount,
                GetChangePercentage(amount, previousAmount),
                current.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).Take(LatestTransactionCount).ToList());
        }
    }

    private static TransactionCategory GetExpenseCategory(TransactionCategory category) =>
        _categories.Contains(category) ? category : TransactionCategory.Others;

    private static decimal? GetChangePercentage(decimal amount, decimal previousAmount) =>
        previousAmount == 0
            ? null
            : Math.Round((amount - previousAmount) / previousAmount * 100, MidpointRounding.AwayFromZero);

    private static DateOnly GetMonthStart(DateOnly date) => new(date.Year, date.Month, 1);
}
