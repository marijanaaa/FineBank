using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Goals.Responses;

public record CategoryLimitResponseDto(TransactionCategory Category, decimal? Amount);

public record CategoryLimitsResponseDto(IReadOnlyList<CategoryLimitResponseDto> Limits);
