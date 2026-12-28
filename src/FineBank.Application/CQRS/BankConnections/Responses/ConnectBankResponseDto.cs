using FineBank.Application.CQRS.Accounts.Responses;

namespace FineBank.Application.CQRS.BankConnections.Responses;

public record ConnectBankResponseDto(
    IReadOnlyList<AccountResponseDto> AddedAccounts,
    IReadOnlyList<AccountResponseDto> AlreadyConnectedAccounts);
