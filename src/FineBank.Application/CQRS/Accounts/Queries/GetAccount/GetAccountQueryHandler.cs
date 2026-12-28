using FineBank.Application.CQRS.Accounts.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections.Repositories;

namespace FineBank.Application.CQRS.Accounts.Queries.GetAccount;

public class GetAccountQueryHandler(
    IAccountRepository accountRepository,
    IBankConnectionRepository connectionRepository,
    ICurrentUser currentUser)
{
    public async Task<AccountResponseDto> Handle(GetAccountQuery query, CancellationToken cancellationToken)
    {
        var account = Throw.OnNull(
            await accountRepository.GetForUserAsync(currentUser.UserId, query.AccountId, cancellationToken),
            () => new EntityNotFoundException("Account"));
        var connection = Throw.OnNull(
            await connectionRepository.GetByIdAsync(account.BankConnectionId, cancellationToken),
            () => new EntityNotFoundException("Account"));

        return AccountResponseDto.FromDomain(account, connection);
    }
}
