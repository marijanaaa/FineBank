using FineBank.Application.CQRS.Transactions.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.Transactions;
using FineBank.Domain.Models.Transactions.Repositories;

namespace FineBank.Application.CQRS.Transactions.Queries.GetTransactions;

public class GetTransactionsQueryHandler(
    ITransactionRepository transactionRepository,
    IAccountRepository accountRepository,
    ICurrentUser currentUser)
{
    public async Task<TransactionPageResponseDto> Handle(GetTransactionsQuery query, CancellationToken cancellationToken)
    {
        TransactionPosition? after = null;
        if (!string.IsNullOrEmpty(query.Cursor))
            TransactionCursor.TryParse(query.Cursor, out after);

        // One more than needed shows whether older transactions exist.
        var found = await transactionRepository.GetPageAsync(
            currentUser.UserId, query.AccountId, query.Filter, after, query.Limit + 1, cancellationToken);

        // Accounts after transactions: a transaction whose account was removed in between is left out.
        var accounts = (await accountRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .ToDictionary(x => x.Id);
        Throw.On(
            () => query.AccountId is { } accountId && !accounts.ContainsKey(accountId),
            () => new EntityNotFoundException("Account"));

        var page = found.Take(query.Limit).ToList();
        return new TransactionPageResponseDto(
            page
                .Where(x => accounts.ContainsKey(x.AccountId))
                .Select(x => TransactionResponseDto.FromDomain(x, accounts[x.AccountId]))
                .ToList(),
            found.Count > query.Limit ? TransactionCursor.Create(page[^1]) : null);
    }
}
