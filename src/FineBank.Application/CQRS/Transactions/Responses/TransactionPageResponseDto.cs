namespace FineBank.Application.CQRS.Transactions.Responses;

/// <param name="NextCursor">Send it to load older transactions. Empty when there are none.</param>
public record TransactionPageResponseDto(IReadOnlyList<TransactionResponseDto> Transactions, string? NextCursor);
