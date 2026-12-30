using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Transactions.Queries.GetTransactions;

public record GetTransactionsQuery(Guid? AccountId, TransactionFilter Filter, string? Cursor, int Limit)
{
    public const int DefaultLimit = 20;

    public const int MaximumLimit = 100;
}
