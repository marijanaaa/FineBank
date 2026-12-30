namespace FineBank.Application.CQRS.Expenses.Queries.GetExpenseComparison;

public class GetExpenseComparisonQueryValidator(TimeProvider timeProvider)
    : ExpensesQueryValidator<GetExpenseComparisonQuery>(timeProvider);
