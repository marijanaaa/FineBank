using FineBank.Application.OpenBanking;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.Models.Bills;
using FineBank.Domain.Models.Bills.Repositories;
using FineBank.Domain.Models.Transactions;
using FineBank.Domain.Models.Transactions.Repositories;
using FineBank.Domain.UnitOfWork;

using Microsoft.Extensions.Logging;

using Wolverine;

namespace FineBank.Application.CQRS.BankConnections.Commands.SyncBankConnection;

public class SyncBankConnectionCommandHandler(
    IBankConnectionRepository connectionRepository,
    IAccountRepository accountRepository,
    ITransactionRepository transactionRepository,
    IBillRepository billRepository,
    IBankDataProvider bankDataProvider,
    IAccessTokenProtector accessTokenProtector,
    IUnitOfWork unitOfWork,
    IMessageBus messageBus,
    TimeProvider timeProvider,
    ILogger<SyncBankConnectionCommandHandler> logger)
{
    public const int MaximumAttempts = 20;

    private static readonly TimeSpan _historyCheckDelay = TimeSpan.FromSeconds(10);

    public async Task Handle(SyncBankConnectionCommand command, CancellationToken cancellationToken)
    {
        var connection = await connectionRepository.GetByIdAsync(command.ConnectionId, cancellationToken);
        if (connection is null)
            return;

        var isLastAttempt = command.Attempt >= MaximumAttempts;
        bool isHistoryComplete;

        try
        {
            var accessToken = accessTokenProtector.Decrypt(connection.EncryptedAccessToken);
            var bankAccounts = await bankDataProvider.GetAccountsAsync(accessToken, cancellationToken);
            var changes = await bankDataProvider.GetTransactionChangesAsync(
                accessToken, connection.SyncCursor, cancellationToken);
            isHistoryComplete = changes.History == BankHistoryStatus.Complete;

            var recurringOutflows = isHistoryComplete
                ? await TryGetRecurringOutflowsAsync(accessToken, cancellationToken)
                : null;

            await SaveAsync(connection, bankAccounts, changes, recurringOutflows, isLastAttempt, cancellationToken);
        }
        catch (BankReconnectRequiredException)
        {
            await ChangeAsync(connection.Id, x => x.RequireReconnect(), cancellationToken);
            return;
        }
        catch (BankAccessLostException)
        {
            logger.LogWarning("The access token of bank connection {ConnectionId} cannot be decrypted", connection.Id);
            await ChangeAsync(connection.Id, x => x.RequireConnectingAgain(), cancellationToken);
            return;
        }
        catch (BankDataUnavailableException exception)
        {
            logger.LogWarning(
                "Updating bank connection {ConnectionId} failed with {ErrorCode}", connection.Id, exception.ErrorCode);
            await ChangeAsync(connection.Id, x => x.RecordFailedUpdate(), cancellationToken);
            isHistoryComplete = connection.Status != BankConnectionStatus.Loading;
        }

        if (!isHistoryComplete && !isLastAttempt)
            await messageBus.ScheduleAsync(command with { Attempt = command.Attempt + 1 }, _historyCheckDelay);
    }

    private async Task<IReadOnlyList<BankRecurringOutflow>?> TryGetRecurringOutflowsAsync(
        string accessToken, CancellationToken cancellationToken)
    {
        try
        {
            return await bankDataProvider.GetRecurringOutflowsAsync(accessToken, cancellationToken);
        }
        catch (BankDataUnavailableException exception) when (exception.ErrorCode == "PRODUCT_NOT_READY")
        {
            return null;
        }
    }

    private Task SaveAsync(
        BankConnection readConnection,
        IReadOnlyList<BankAccount> bankAccounts,
        BankTransactionChanges changes,
        IReadOnlyList<BankRecurringOutflow>? recurringOutflows,
        bool isLastAttempt,
        CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async () =>
            {
                var connection = await connectionRepository.LockAsync(readConnection.Id, cancellationToken);

                if (connection is null || connection.SyncCursor != readConnection.SyncCursor)
                    return;

                var accounts = await SaveAccountsAsync(connection, bankAccounts, cancellationToken);
                await SaveTransactionsAsync(connection, accounts, changes, cancellationToken);

                if (recurringOutflows is not null)
                    await SaveBillsAsync(connection, accounts, recurringOutflows, cancellationToken);

                connection.RecordUpdate(
                    changes.Cursor,
                    isDataAvailable: isLastAttempt || changes.History != BankHistoryStatus.NotReady,
                    timeProvider.GetUtcNow());
                await unitOfWork.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);

    private async Task SaveBillsAsync(
        BankConnection connection,
        Dictionary<string, Account> accounts,
        IReadOnlyList<BankRecurringOutflow> recurringOutflows,
        CancellationToken cancellationToken)
    {
        var accountIds = accounts.Values.Select(x => x.Id).ToList();
        var bills = (await billRepository.GetByAccountIdsAsync(accountIds, cancellationToken))
            .ToDictionary(x => x.ProviderStreamId);
        var seenStreamIds = new HashSet<string>();

        foreach (var outflow in recurringOutflows)
        {
            if (!accounts.TryGetValue(outflow.ProviderAccountId, out var account) || account.IsRemoved)
                continue;

            seenStreamIds.Add(outflow.ProviderStreamId);

            if (bills.TryGetValue(outflow.ProviderStreamId, out var bill))
            {
                bill.UpdateFromBank(
                    outflow.Name,
                    outflow.Frequency,
                    outflow.Amount,
                    outflow.NextDueDate,
                    outflow.LastChargeDate,
                    outflow.LatestProviderTransactionId);
            }
            else
            {
                bill = Bill.Create(
                    connection.UserId,
                    account.Id,
                    outflow.ProviderStreamId,
                    outflow.Name,
                    outflow.Frequency,
                    outflow.Amount,
                    outflow.NextDueDate,
                    outflow.LastChargeDate,
                    outflow.LatestProviderTransactionId);
                billRepository.Add(bill);
            }
        }

        foreach (var bill in bills.Values.Where(x => x.IsActive && !seenStreamIds.Contains(x.ProviderStreamId)))
            bill.Deactivate();
    }

    private async Task<Dictionary<string, Account>> SaveAccountsAsync(
        BankConnection connection, IReadOnlyList<BankAccount> bankAccounts, CancellationToken cancellationToken)
    {
        var accounts = (await accountRepository.GetByConnectionIncludingRemovedAsync(connection.Id, cancellationToken))
            .ToDictionary(x => x.ProviderAccountId);

        foreach (var x in bankAccounts)
        {
            if (!accounts.TryGetValue(x.ProviderAccountId, out var account))
            {
                account = Account.Create(
                    connection.UserId, connection.Id, x.ProviderAccountId, x.Name, x.LastDigits, x.Type, x.Balance, x.Currency);
                accountRepository.Add(account);
                accounts.Add(x.ProviderAccountId, account);
            }
            else if (!account.IsRemoved)
            {
                account.UpdateFromBank(x.Name, x.LastDigits, x.Type, x.Balance, x.Currency);
            }
        }

        return accounts;
    }

    private async Task SaveTransactionsAsync(
        BankConnection connection,
        Dictionary<string, Account> accounts,
        BankTransactionChanges changes,
        CancellationToken cancellationToken)
    {
        var changedIds = changes.AddedOrModified.Select(x => x.Details.ProviderTransactionId).ToHashSet();
        var pendingIds = changes.AddedOrModified.Select(x => x.PendingTransactionId).OfType<string>();

        var stored = (await transactionRepository.GetByProviderIdsAsync(
                changedIds.Union(pendingIds).ToList(), cancellationToken))
            .ToDictionary(x => x.ProviderTransactionId);

        foreach (var (providerAccountId, pendingId, details) in changes.AddedOrModified)
        {
            if (!accounts.TryGetValue(providerAccountId, out var account) || account.IsRemoved)
                continue;

            if (stored.TryGetValue(details.ProviderTransactionId, out var transaction)
                || (pendingId is not null && stored.Remove(pendingId, out transaction)))
            {
                transaction.Update(details);
            }
            else
            {
                transaction = Transaction.Create(connection.UserId, account.Id, details);
                transactionRepository.Add(transaction);
            }

            stored[details.ProviderTransactionId] = transaction;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transactionRepository.RemoveByProviderIdsAsync(connection.Id, changes.RemovedIds, cancellationToken);

        var isFullHistory = connection.SyncCursor is null && changes.History == BankHistoryStatus.Complete;
        if (isFullHistory)
            await transactionRepository.RemoveAllExceptAsync(connection.Id, changedIds, cancellationToken);
    }

    private Task ChangeAsync(Guid connectionId, Action<BankConnection> change, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(
            async () =>
            {
                var connection = await connectionRepository.LockAsync(connectionId, cancellationToken);
                if (connection is null)
                    return;

                change(connection);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            },
            cancellationToken);
}
