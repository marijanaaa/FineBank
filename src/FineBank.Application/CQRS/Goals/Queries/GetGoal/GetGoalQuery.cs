namespace FineBank.Application.CQRS.Goals.Queries.GetGoal;

public record GetGoalQuery(DateOnly? Today, DateOnly? Month);
