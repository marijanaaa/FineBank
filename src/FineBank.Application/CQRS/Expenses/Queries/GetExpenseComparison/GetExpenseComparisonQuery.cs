using FineBank.Domain.Models.Expenses;

namespace FineBank.Application.CQRS.Expenses.Queries.GetExpenseComparison;

public record GetExpenseComparisonQuery(ComparisonPeriod Period, DateOnly? Today) : IExpensesQuery;
