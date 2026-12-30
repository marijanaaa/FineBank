namespace FineBank.Application.CQRS.Goals.Responses;

public record SavingsChartResponseDto(DateOnly Month, IReadOnlyList<SavingsChartPointResponseDto> Points);
