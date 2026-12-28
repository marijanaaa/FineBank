using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.Models.Transactions.Repositories;
using FineBank.Domain.UnitOfWork;

namespace FineBank.Application.CQRS.Accounts.Commands.RemoveAccount;

public class RemoveAccountCommandHandler(
    IAccountRepository accountRepository,
    IBankConnectionRepository connectionRepository,
    ITransactionRepository transactionRepository,
    IBankDataProvider bankDataProvider,
    IAccessTokenProtector accessTokenProtector,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
{
    public async Task Handle(RemoveAccountCommand command, CancellationToken cancellationToken)
    {
        var account = Throw.OnNull(
            await accountRepository.GetForUserAsync(currentUser.UserId, command.AccountId, cancellationToken),
            () => new EntityNotFoundException("Account"));

        await unitOfWork.ExecuteInTransactionAsync(
            async () =>
            {
                var connection = Throw.OnNull(
                    await connectionRepository.LockAsync(account.BankConnectionId, cancellationToken),
                    () => new EntityNotFoundException("Account"));
                var accounts = await accountRepository.GetByConnectionIncludingRemovedAsync(connection.Id, cancellationToken);

                account.Remove();
                await transactionRepository.RemoveAllForAccountAsync(account.Id, cancellationToken);

                if (accounts.All(x => x.IsRemoved))
                {
                    await bankDataProvider.EndAccessAsync(
                        accessTokenProtector.Decrypt(connection.EncryptedAccessToken), cancellationToken);
                    connectionRepository.Remove(connection);
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);
    }
}
