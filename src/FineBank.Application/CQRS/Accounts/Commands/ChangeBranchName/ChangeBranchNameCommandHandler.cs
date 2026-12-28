using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.UnitOfWork;

namespace FineBank.Application.CQRS.Accounts.Commands.ChangeBranchName;

public class ChangeBranchNameCommandHandler(
    IAccountRepository accountRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
{
    public async Task Handle(ChangeBranchNameCommand command, CancellationToken cancellationToken)
    {
        var account = Throw.OnNull(
            await accountRepository.GetForUserAsync(currentUser.UserId, command.AccountId, cancellationToken),
            () => new EntityNotFoundException("Account"));

        account.ChangeBranchName(command.BranchName);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
