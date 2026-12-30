using FineBank.Domain.Models.Goals;

namespace FineBank.Application.CQRS.Goals.Responses;

public record GoalResponseDto(
    decimal TargetAmount, decimal PresentAmount, bool IsEditable, GoalSummaryResponseDto? PreviousMonth)
{
    public static GoalResponseDto FromDomain(MonthlyGoal? goal, MonthlyGoal? previousMonth, bool isEditable) =>
        new(
            goal?.TargetAmount ?? 0,
            goal?.PresentAmount ?? 0,
            isEditable,
            previousMonth is null ? null : new GoalSummaryResponseDto(previousMonth.TargetAmount, previousMonth.PresentAmount));
}

public record GoalSummaryResponseDto(decimal TargetAmount, decimal PresentAmount);
