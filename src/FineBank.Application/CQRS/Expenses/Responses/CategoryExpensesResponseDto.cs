using FineBank.Domain.Models.Expenses;
using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Expenses.Responses;

public record CategoryExpensesResponseDto(
    TransactionCategory Category,
    decimal Amount,
    decimal? ChangePercentage,
    IReadOnlyList<CategoryTransactionResponseDto> LatestTransactions)
{
    public static CategoryExpensesResponseDto FromDomain(CategoryExpenses expenses) =>
        new(
            expenses.Category,
            expenses.Amount,
            expenses.ChangePercentage,
            expenses.LatestTransactions.Select(CategoryTransactionResponseDto.FromDomain).ToList());
}
