using FineBank.Application.CQRS.Expenses.Queries.GetCategoryExpenses;
using FineBank.Application.CQRS.Expenses.Queries.GetExpenseComparison;
using FineBank.Application.CQRS.Expenses.Responses;
using FineBank.Domain.Models.Expenses;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Expenses.Controllers;

[ApiController]
[Route("api/expenses")]
public class ExpensesController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet("comparison")]
    [ProducesResponseType<ExpenseComparisonResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetComparison(
        CancellationToken cancellationToken,
        ComparisonPeriod period = ComparisonPeriod.Monthly,
        DateOnly? today = null) =>
        Ok(await messageBus.InvokeAsync<ExpenseComparisonResponseDto>(
            new GetExpenseComparisonQuery(period, today), cancellationToken));

    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<CategoryExpensesResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken, DateOnly? today = null) =>
        Ok(await messageBus.InvokeAsync<IReadOnlyList<CategoryExpensesResponseDto>>(
            new GetCategoryExpensesQuery(today), cancellationToken));
}
