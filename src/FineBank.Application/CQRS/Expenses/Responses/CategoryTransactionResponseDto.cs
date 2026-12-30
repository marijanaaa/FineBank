using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Expenses.Responses;

public record CategoryTransactionResponseDto(Guid Id, DateOnly Date, string Description, decimal Amount)
{
    public static CategoryTransactionResponseDto FromDomain(Transaction transaction) =>
        new(transaction.Id, transaction.Date, transaction.Description, transaction.Amount);
}
