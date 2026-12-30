namespace FineBank.Domain.Models.Expenses;

public record ExpenseComparisonPoint(DateOnly StartDate, decimal? Current, decimal? Previous);
