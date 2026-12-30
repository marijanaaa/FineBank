using FineBank.Application.CQRS.Goals.Commands.SetCategoryLimit;
using FineBank.Application.CQRS.Goals.Commands.SetGoal;
using FineBank.Application.CQRS.Goals.Queries.GetCategoryLimits;
using FineBank.Application.CQRS.Goals.Queries.GetGoal;
using FineBank.Application.CQRS.Goals.Queries.GetSavingsChart;
using FineBank.Application.CQRS.Goals.Responses;
using FineBank.Domain.Models.Transactions;
using FineBank.Presentation.WebApi.Api.Goals.Requests;

using Microsoft.AspNetCore.Mvc;

using Wolverine;

namespace FineBank.Presentation.WebApi.Api.Goals.Controllers;

[ApiController]
[Route("api/goals")]
public class GoalsController(IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<GoalResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken, DateOnly? today = null, DateOnly? month = null) =>
        Ok(await messageBus.InvokeAsync<GoalResponseDto>(new GetGoalQuery(today, month), cancellationToken));

    [HttpPatch]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Set(SetGoalRequestDto request, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(
            new SetGoalCommand(request.TargetAmount, request.PresentAmount, request.Today), cancellationToken);
        return NoContent();
    }

    [HttpGet("savings-chart")]
    [ProducesResponseType<SavingsChartResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetSavingsChart(
        DateOnly month, CancellationToken cancellationToken, DateOnly? today = null) =>
        Ok(await messageBus.InvokeAsync<SavingsChartResponseDto>(
            new GetSavingsChartQuery(month, today), cancellationToken));

    [HttpGet("category-limits")]
    [ProducesResponseType<CategoryLimitsResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategoryLimits(CancellationToken cancellationToken) =>
        Ok(await messageBus.InvokeAsync<CategoryLimitsResponseDto>(new GetCategoryLimitsQuery(), cancellationToken));

    [HttpPatch("category-limits/{category}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetCategoryLimit(
        TransactionCategory category, SetCategoryLimitRequestDto request, CancellationToken cancellationToken)
    {
        await messageBus.InvokeAsync(new SetCategoryLimitCommand(category, request.Amount), cancellationToken);
        return NoContent();
    }
}
