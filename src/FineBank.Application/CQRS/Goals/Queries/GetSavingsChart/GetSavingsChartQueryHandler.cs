using FineBank.Application.CQRS.Goals.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;

namespace FineBank.Application.CQRS.Goals.Queries.GetSavingsChart;

public class GetSavingsChartQueryHandler(
    IGoalProgressRepository goalProgressRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task<SavingsChartResponseDto> Handle(
        GetSavingsChartQuery query, CancellationToken cancellationToken)
    {
        var today = query.Today ?? timeProvider.GetUtcToday();
        var month = query.Month;
        var previousMonth = month.AddMonths(-1);

        var currentMonthEntries = await goalProgressRepository.GetBetweenAsync(
            currentUser.UserId, month, month.AddMonths(1).AddDays(-1), cancellationToken);
        var previousMonthEntries = await goalProgressRepository.GetBetweenAsync(
            currentUser.UserId, previousMonth, month.AddDays(-1), cancellationToken);

        var points = SavingsChart.Calculate(month, today, currentMonthEntries, previousMonthEntries);

        return new SavingsChartResponseDto(
            month, points.Select(SavingsChartPointResponseDto.FromDomain).ToList());
    }
}
