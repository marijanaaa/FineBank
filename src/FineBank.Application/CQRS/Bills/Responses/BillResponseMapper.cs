using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.Bills;
using FineBank.Domain.Models.Transactions.Repositories;

namespace FineBank.Application.CQRS.Bills.Responses;

public static class BillResponseMapper
{
    public static async Task<IReadOnlyList<BillResponseDto>> ToResponsesAsync(
        IReadOnlyList<Bill> bills,
        IReadOnlyDictionary<Guid, Account> accountsById,
        IReadOnlyDictionary<Guid, BankConnection> connectionsById,
        ITransactionRepository transactionRepository,
        CancellationToken cancellationToken)
    {
        var transactionIds = bills
            .Select(x => x.LatestProviderTransactionId)
            .OfType<string>()
            .Distinct()
            .ToList();
        var logosByTransactionId = (await transactionRepository.GetByProviderIdsAsync(transactionIds, cancellationToken))
            .ToDictionary(x => x.ProviderTransactionId, x => x.LogoUrl);

        return bills
            .Where(x => accountsById.ContainsKey(x.AccountId))
            .Select(x =>
            {
                var account = accountsById[x.AccountId];
                var logoUrl = x.LatestProviderTransactionId is not null
                    ? logosByTransactionId.GetValueOrDefault(x.LatestProviderTransactionId)
                    : null;
                return BillResponseDto.FromDomain(x, account, connectionsById[account.BankConnectionId], logoUrl);
            })
            .ToList();
    }
}
