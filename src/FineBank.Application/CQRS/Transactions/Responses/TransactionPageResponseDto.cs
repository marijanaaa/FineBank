namespace FineBank.Application.CQRS.Transactions.Responses;

public record TransactionPageResponseDto(IReadOnlyList<TransactionResponseDto> Transactions, string? NextCursor);
