using FineBank.Application.CQRS.Accounts.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections.Repositories;

namespace FineBank.Application.CQRS.Accounts.Queries.GetAccounts;

public class GetAccountsQueryHandler(
    IAccountRepository accountRepository,
    IBankConnectionRepository connectionRepository,
    ICurrentUser currentUser)
{
    public async Task<AccountsResponseDto> Handle(GetAccountsQuery query, CancellationToken cancellationToken)
    {
        // Accounts first: a connection that is removed in between then hides its accounts instead of breaking the page.
        var accounts = await accountRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken);
        var connections = await connectionRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken);

        var connected = accounts
            .Join(connections, x => x.BankConnectionId, x => x.Id, (account, connection) => (account, connection))
            .ToList();

        return new AccountsResponseDto(
            TotalBalance.Calculate(connected.Select(x => x.account)),
            connected.Select(x => AccountResponseDto.FromDomain(x.account, x.connection)).ToList());
    }
}
