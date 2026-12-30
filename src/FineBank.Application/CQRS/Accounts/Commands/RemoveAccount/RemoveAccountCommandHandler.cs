using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.Models.Transactions.Repositories;
using FineBank.Domain.UnitOfWork;

using Microsoft.Extensions.Logging;

namespace FineBank.Application.CQRS.Accounts.Commands.RemoveAccount;

public class RemoveAccountCommandHandler(
    IAccountRepository accountRepository,
    IBankConnectionRepository connectionRepository,
    ITransactionRepository transactionRepository,
    IBankDataProvider bankDataProvider,
    IAccessTokenProtector accessTokenProtector,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ILogger<RemoveAccountCommandHandler> logger)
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
                    await EndAccessAsync(connection, cancellationToken);
                    connectionRepository.Remove(connection);
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);
    }

    private async Task EndAccessAsync(BankConnection connection, CancellationToken cancellationToken)
    {
        try
        {
            var accessToken = accessTokenProtector.Decrypt(connection.EncryptedAccessToken);
            await bankDataProvider.EndAccessAsync(accessToken, cancellationToken);
        }
        catch (BankAccessLostException)
        {
            logger.LogWarning("Bank connection {ConnectionId} was removed without ending its access", connection.Id);
        }
    }
}
