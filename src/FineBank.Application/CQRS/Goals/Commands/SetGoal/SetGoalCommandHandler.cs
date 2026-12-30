using FineBank.Application.Identity;
using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Domain.UnitOfWork;

namespace FineBank.Application.CQRS.Goals.Commands.SetGoal;

public class SetGoalCommandHandler(
    IMonthlyGoalRepository goalRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task Handle(SetGoalCommand command, CancellationToken cancellationToken)
    {
        var today = command.Today ?? timeProvider.GetUtcToday();
        var month = new DateOnly(today.Year, today.Month, 1);

        var goal = await goalRepository.GetForUserAsync(currentUser.UserId, month, cancellationToken);
        if (goal is null)
        {
            goal = MonthlyGoal.Create(currentUser.UserId, month, command.TargetAmount, command.PresentAmount);
            goalRepository.Add(goal);
        }
        else
        {
            goal.Update(command.TargetAmount, command.PresentAmount);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
