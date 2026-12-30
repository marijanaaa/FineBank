namespace FineBank.Domain.Models.Goals;

public record SavingsChartPoint(DateOnly Date, decimal? Current, decimal? Previous);
