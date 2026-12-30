using FineBank.Application.CQRS.Accounts.Responses;
using FineBank.Application.CQRS.Bills.Responses;
using FineBank.Application.CQRS.Search.Responses;
using FineBank.Application.CQRS.Transactions.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.Models.Bills.Repositories;
using FineBank.Domain.Models.Transactions.Repositories;

namespace FineBank.Application.CQRS.Search.Queries.GetSearchResults;

public class GetSearchResultsQueryHandler(
    ITransactionRepository transactionRepository,
    IAccountRepository accountRepository,
    IBankConnectionRepository connectionRepository,
    IBillRepository billRepository,
    ICurrentUser currentUser)
{
    private const int ResultLimit = 5;
    private const int MinimumQueryLength = 2;

    public async Task<SearchResponseDto> Handle(GetSearchResultsQuery query, CancellationToken cancellationToken)
    {
        var term = query.Query.Trim();
        if (term.Length < MinimumQueryLength)
            return new SearchResponseDto([], [], []);

        var accounts = (await accountRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .ToDictionary(x => x.Id);
        var connections = (await connectionRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .ToDictionary(x => x.Id);

        var transactions = await transactionRepository.SearchAsync(
            currentUser.UserId, term, ResultLimit, cancellationToken);
        var transactionResults = transactions
            .Where(x => accounts.ContainsKey(x.AccountId))
            .Select(x => TransactionResponseDto.FromDomain(x, accounts[x.AccountId]))
            .ToList();

        var accountResults = accounts.Values
            .Where(x => connections.ContainsKey(x.BankConnectionId))
            .Where(x => Matches(x.Name, term) || Matches(connections[x.BankConnectionId].BankName, term))
            .Take(ResultLimit)
            .Select(x => AccountResponseDto.FromDomain(x, connections[x.BankConnectionId]))
            .ToList();

        var bills = (await billRepository.GetActiveForUserAsync(currentUser.UserId, cancellationToken))
            .Where(x => Matches(x.Name, term))
            .Take(ResultLimit)
            .ToList();
        var billResults = await BillResponseMapper.ToResponsesAsync(
            bills, accounts, connections, transactionRepository, cancellationToken);

        return new SearchResponseDto(transactionResults, accountResults, billResults);
    }

    private static bool Matches(string value, string term) => value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
