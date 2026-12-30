namespace FineBank.Application.CQRS.Goals.Commands.SetGoal;

public record SetGoalCommand(decimal TargetAmount, decimal PresentAmount, DateOnly? Today);
