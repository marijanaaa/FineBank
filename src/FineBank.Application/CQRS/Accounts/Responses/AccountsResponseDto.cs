namespace FineBank.Application.CQRS.Accounts.Responses;

public record AccountsResponseDto(decimal TotalBalance, IReadOnlyList<AccountResponseDto> Accounts);
