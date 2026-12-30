using FineBank.Application.CQRS.Accounts.Responses;
using FineBank.Application.CQRS.BankConnections.Commands.SyncBankConnection;
using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Application.Identity;
using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.UnitOfWork;

using Microsoft.Extensions.Logging;

using Wolverine;

namespace FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;

public class ConnectBankCommandHandler(
    IBankConnectionRepository connectionRepository,
    IAccountRepository accountRepository,
    IBankDataProvider bankDataProvider,
    IAccessTokenProtector accessTokenProtector,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IMessageBus messageBus,
    TimeProvider timeProvider,
    ILogger<ConnectBankCommandHandler> logger)
{
    public async Task<ConnectBankResponseDto> Handle(ConnectBankCommand command, CancellationToken cancellationToken)
    {
        var access = await bankDataProvider.ExchangePublicTokenAsync(command.PublicToken, cancellationToken);
        var isAccessUsed = false;

        try
        {
            var bank = await bankDataProvider.GetBankAsync(access.AccessToken, cancellationToken);
            var bankAccounts = await bankDataProvider.GetAccountsAsync(access.AccessToken, cancellationToken);
            var knownAccounts = await GetKnownAccountsAsync(bank.InstitutionId, cancellationToken);

            var matches = bankAccounts.Select(x => new Match(x, FindKnown(knownAccounts, x))).ToList();

            if (matches.Count > 0 && matches.All(x => x.Known is not null))
                return await KeepExistingConnectionsAsync(matches, cancellationToken);

            var response = await AddConnectionAsync(access, bank, matches, cancellationToken);
            isAccessUsed = true;
            return response;
        }
        finally
        {
            if (!isAccessUsed)
                await EndUnusedAccessAsync(access);
        }
    }

    private async Task EndUnusedAccessAsync(BankAccess access)
    {
        try
        {
            await bankDataProvider.EndAccessAsync(access.AccessToken, CancellationToken.None);
        }
        catch (BankDataUnavailableException exception)
        {
            logger.LogWarning("Ending an unused bank access failed with {ErrorCode}", exception.ErrorCode);
        }
    }

    private async Task<IReadOnlyList<Account>> GetKnownAccountsAsync(
        string institutionId, CancellationToken cancellationToken)
    {
        var accounts = await accountRepository.GetByInstitutionIncludingRemovedAsync(
            currentUser.UserId, institutionId, cancellationToken);
        var lostConnectionIds = (await connectionRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .Where(x => x.Status == BankConnectionStatus.ConnectAgainRequired)
            .Select(x => x.Id)
            .ToHashSet();

        return accounts.Where(x => !x.IsRemoved || !lostConnectionIds.Contains(x.BankConnectionId)).ToList();
    }

    private static Account? FindKnown(IEnumerable<Account> knownAccounts, BankAccount bankAccount) =>
        knownAccounts
            .Where(x => x.IsSameBankAccount(bankAccount.Name, bankAccount.LastDigits))
            .OrderBy(x => x.IsRemoved)
            .FirstOrDefault();

    private async Task<ConnectBankResponseDto> AddConnectionAsync(
        BankAccess access, Bank bank, List<Match> matches, CancellationToken cancellationToken)
    {
        var connection = BankConnection.Create(
            currentUser.UserId,
            access.ItemId,
            accessTokenProtector.Encrypt(access.AccessToken),
            bank.InstitutionId,
            bank.Name,
            bank.Logo,
            timeProvider.GetUtcNow());
        connectionRepository.Add(connection);

        var added = new List<Account>();
        var alreadyConnected = new List<Account>();
        foreach (var (bankAccount, known) in matches)
        {
            var account = Account.Create(
                connection.UserId,
                connection.Id,
                bankAccount.ProviderAccountId,
                bankAccount.Name,
                bankAccount.LastDigits,
                bankAccount.Type,
                bankAccount.Balance,
                bankAccount.Currency);
            accountRepository.Add(account);

            if (known is { IsRemoved: false })
            {
                account.Remove();
                alreadyConnected.Add(known);
            }
            else
            {
                added.Add(account);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await messageBus.PublishAsync(new SyncBankConnectionCommand(connection.Id));

        return await CreateResponseAsync(added, alreadyConnected, cancellationToken);
    }

    private async Task<ConnectBankResponseDto> KeepExistingConnectionsAsync(
        List<Match> matches, CancellationToken cancellationToken)
    {
        var restored = matches.Where(x => x.Known!.IsRemoved).ToList();
        var alreadyConnected = matches.Where(x => !x.Known!.IsRemoved).Select(x => x.Known!).ToList();

        foreach (var matchesOfConnection in restored.GroupBy(x => x.Known!.BankConnectionId))
        {
            await unitOfWork.ExecuteInTransactionAsync(
                async () =>
                {
                    var connection = await connectionRepository.LockAsync(matchesOfConnection.Key, cancellationToken);
                    connection?.ReloadHistory();
                    foreach (var (bankAccount, known) in matchesOfConnection)
                        known!.Restore(bankAccount.Balance, bankAccount.Currency);

                    await unitOfWork.SaveChangesAsync(cancellationToken);
                },
                cancellationToken);
            await messageBus.PublishAsync(new SyncBankConnectionCommand(matchesOfConnection.Key));
        }

        return await CreateResponseAsync(restored.Select(x => x.Known!), alreadyConnected, cancellationToken);
    }

    private async Task<ConnectBankResponseDto> CreateResponseAsync(
        IEnumerable<Account> added, IEnumerable<Account> alreadyConnected, CancellationToken cancellationToken)
    {
        var connections = (await connectionRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .ToDictionary(x => x.Id);

        return new ConnectBankResponseDto(ToResponse(added), ToResponse(alreadyConnected));

        List<AccountResponseDto> ToResponse(IEnumerable<Account> accounts) =>
            accounts.Select(x => AccountResponseDto.FromDomain(x, connections[x.BankConnectionId])).ToList();
    }

    private record Match(BankAccount BankAccount, Account? Known);
}
