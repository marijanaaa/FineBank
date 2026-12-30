using FineBank.Application.CQRS.Expenses.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Expenses;
using FineBank.Domain.Models.Transactions.Repositories;

namespace FineBank.Application.CQRS.Expenses.Queries.GetExpenseComparison;

public class GetExpenseComparisonQueryHandler(
    ITransactionRepository transactionRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task<ExpenseComparisonResponseDto> Handle(
        GetExpenseComparisonQuery query, CancellationToken cancellationToken)
    {
        var today = query.Today ?? timeProvider.GetUtcToday();

        var firstTransactionDate = await transactionRepository.GetFirstDateAsync(currentUser.UserId, cancellationToken);
        var expenses = await transactionRepository.GetDailyExpensesAsync(
            currentUser.UserId, ExpenseComparison.GetFirstDate(query.Period, today), today, cancellationToken);

        return new ExpenseComparisonResponseDto(
            query.Period,
            ExpenseComparison.Calculate(query.Period, today, firstTransactionDate, expenses)
                .Select(ExpenseComparisonPointResponseDto.FromDomain)
                .ToList());
    }
}
