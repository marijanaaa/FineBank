using FineBank.Application.CQRS.Expenses.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Expenses;
using FineBank.Domain.Models.Transactions.Repositories;

namespace FineBank.Application.CQRS.Expenses.Queries.GetCategoryExpenses;

public class GetCategoryExpensesQueryHandler(
    ITransactionRepository transactionRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<CategoryExpensesResponseDto>> Handle(
        GetCategoryExpensesQuery query, CancellationToken cancellationToken)
    {
        var today = query.Today ?? timeProvider.GetUtcToday();

        var expenses = await transactionRepository.GetExpensesAsync(
            currentUser.UserId, CategoryExpenses.GetFirstDate(today), today, cancellationToken);

        return CategoryExpenses.Calculate(today, expenses).Select(CategoryExpensesResponseDto.FromDomain).ToList();
    }
}
