using FineBank.Domain.Models.Goals;

namespace FineBank.Application.CQRS.Goals.Responses;

public record SavingsChartPointResponseDto(DateOnly Date, decimal? CurrentAmount, decimal? PreviousAmount)
{
    public static SavingsChartPointResponseDto FromDomain(SavingsChartPoint point) =>
        new(point.Date, point.Current, point.Previous);
}
