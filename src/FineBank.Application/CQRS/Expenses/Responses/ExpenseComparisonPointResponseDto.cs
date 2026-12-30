using FineBank.Domain.Models.Expenses;

namespace FineBank.Application.CQRS.Expenses.Responses;

public record ExpenseComparisonPointResponseDto(DateOnly StartDate, decimal? CurrentAmount, decimal? PreviousAmount)
{
    public static ExpenseComparisonPointResponseDto FromDomain(ExpenseComparisonPoint point) =>
        new(point.StartDate, point.Current, point.Previous);
}
