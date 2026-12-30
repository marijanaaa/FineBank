namespace FineBank.Presentation.WebApi.Api.Goals.Requests;

public record SetGoalRequestDto(decimal TargetAmount, decimal PresentAmount, DateOnly? Today);
