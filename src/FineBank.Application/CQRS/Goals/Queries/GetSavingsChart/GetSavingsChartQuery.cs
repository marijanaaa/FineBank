namespace FineBank.Application.CQRS.Goals.Queries.GetSavingsChart;

public record GetSavingsChartQuery(DateOnly Month, DateOnly? Today);
