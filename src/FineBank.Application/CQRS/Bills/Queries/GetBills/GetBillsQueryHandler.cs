using FineBank.Application.CQRS.Bills.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Accounts.Repositories;
using FineBank.Domain.Models.BankConnections.Repositories;
using FineBank.Domain.Models.Bills.Repositories;
using FineBank.Domain.Models.Transactions.Repositories;

namespace FineBank.Application.CQRS.Bills.Queries.GetBills;

public class GetBillsQueryHandler(
    IBillRepository billRepository,
    IAccountRepository accountRepository,
    IBankConnectionRepository connectionRepository,
    ITransactionRepository transactionRepository,
    ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<BillResponseDto>> Handle(GetBillsQuery query, CancellationToken cancellationToken)
    {
        var bills = await billRepository.GetActiveForUserAsync(currentUser.UserId, cancellationToken);
        var accounts = (await accountRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .ToDictionary(x => x.Id);
        var connections = (await connectionRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken))
            .ToDictionary(x => x.Id);

        return await BillResponseMapper.ToResponsesAsync(
            bills, accounts, connections, transactionRepository, cancellationToken);
    }
}
