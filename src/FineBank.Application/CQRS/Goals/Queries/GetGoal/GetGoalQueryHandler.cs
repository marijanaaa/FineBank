using FineBank.Application.CQRS.Goals.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Domain.UnitOfWork;

namespace FineBank.Application.CQRS.Goals.Queries.GetGoal;

public class GetGoalQueryHandler(
    IMonthlyGoalRepository goalRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task<GoalResponseDto> Handle(GetGoalQuery query, CancellationToken cancellationToken)
    {
        var today = query.Today ?? timeProvider.GetUtcToday();
        var currentMonth = new DateOnly(today.Year, today.Month, 1);
        var month = query.Month ?? currentMonth;
        var isCurrentMonth = month == currentMonth;

        var goal = await goalRepository.GetForUserAsync(currentUser.UserId, month, cancellationToken);
        var previousMonth = await goalRepository.GetLatestBeforeAsync(currentUser.UserId, month, cancellationToken);

        if (goal is null && isCurrentMonth)
        {
            goal = MonthlyGoal.StartNewMonth(currentUser.UserId, month, previousMonth);
            goalRepository.Add(goal);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return GoalResponseDto.FromDomain(goal, previousMonth, isCurrentMonth);
    }
}
