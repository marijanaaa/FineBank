using FineBank.Application.CQRS.Goals.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.Goals.Repositories;
using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Goals.Queries.GetCategoryLimits;

public class GetCategoryLimitsQueryHandler(ICategoryLimitRepository limitRepository, ICurrentUser currentUser)
{
    public async Task<CategoryLimitsResponseDto> Handle(
        GetCategoryLimitsQuery query, CancellationToken cancellationToken)
    {
        var limits = await limitRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken);
        var amountByCategory = limits.ToDictionary(x => x.Category, x => x.Amount);

        return new CategoryLimitsResponseDto(
            SpendingCategories.All.Select(category => new CategoryLimitResponseDto(
                category, amountByCategory.TryGetValue(category, out var amount) ? amount : null)).ToList());
    }
}
