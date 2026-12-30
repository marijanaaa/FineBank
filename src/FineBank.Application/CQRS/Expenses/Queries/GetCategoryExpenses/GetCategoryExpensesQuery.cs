namespace FineBank.Application.CQRS.Expenses.Queries.GetCategoryExpenses;

public record GetCategoryExpensesQuery(DateOnly? Today) : IExpensesQuery;
