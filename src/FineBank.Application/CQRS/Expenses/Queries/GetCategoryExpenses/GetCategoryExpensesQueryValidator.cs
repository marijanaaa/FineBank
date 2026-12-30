namespace FineBank.Application.CQRS.Expenses.Queries.GetCategoryExpenses;

public class GetCategoryExpensesQueryValidator(TimeProvider timeProvider)
    : ExpensesQueryValidator<GetCategoryExpensesQuery>(timeProvider);
