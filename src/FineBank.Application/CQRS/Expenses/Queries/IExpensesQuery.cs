namespace FineBank.Application.CQRS.Expenses.Queries;

public interface IExpensesQuery
{
    DateOnly? Today { get; }
}
