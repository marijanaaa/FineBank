using FineBank.Domain.Models.Expenses;

namespace FineBank.Application.CQRS.Expenses.Responses;

public record ExpenseComparisonResponseDto(
    ComparisonPeriod Period, IReadOnlyList<ExpenseComparisonPointResponseDto> Points);
