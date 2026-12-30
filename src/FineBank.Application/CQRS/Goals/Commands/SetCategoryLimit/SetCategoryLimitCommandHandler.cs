using FineBank.Application.Identity;
using FineBank.Domain.Models.Goals;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Domain.UnitOfWork;

namespace FineBank.Application.CQRS.Goals.Commands.SetCategoryLimit;

public class SetCategoryLimitCommandHandler(
    ICategoryLimitRepository limitRepository, IUnitOfWork unitOfWork, ICurrentUser currentUser)
{
    public async Task Handle(SetCategoryLimitCommand command, CancellationToken cancellationToken)
    {
        var limit = await limitRepository.GetForUserAsync(currentUser.UserId, command.Category, cancellationToken);
        if (limit is null)
        {
            limit = CategoryLimit.Create(currentUser.UserId, command.Category, command.Amount);
            limitRepository.Add(limit);
        }
        else
        {
            limit.Change(command.Amount);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
