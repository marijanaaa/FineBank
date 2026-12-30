using FineBank.Application.CQRS.Accounts.Responses;
using FineBank.Application.CQRS.Bills.Responses;
using FineBank.Application.CQRS.Transactions.Responses;

namespace FineBank.Application.CQRS.Search.Responses;

public record SearchResponseDto(
    IReadOnlyList<TransactionResponseDto> Transactions,
    IReadOnlyList<AccountResponseDto> Accounts,
    IReadOnlyList<BillResponseDto> Bills);
