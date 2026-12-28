using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Transactions.Queries.GetTransactions;

/// <param name="AccountId">One account, or empty for all accounts.</param>
public record GetTransactionsQuery(Guid? AccountId, TransactionFilter Filter, string? Cursor, int Limit)
{
    public const int DefaultLimit = 20;

    public const int MaximumLimit = 100;
}
