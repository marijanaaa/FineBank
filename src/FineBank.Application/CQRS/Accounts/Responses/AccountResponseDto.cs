using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.BankConnections;

namespace FineBank.Application.CQRS.Accounts.Responses;

public record AccountResponseDto(
    Guid Id,
    Guid BankConnectionId,
    AccountType Type,
    string Name,
    string BankName,
    string? BankLogo,
    string? LastDigits,
    decimal? Balance,
    string? Currency,
    string? BranchName,
    BankConnectionStatus ConnectionStatus,
    DateTimeOffset? LastUpdatedAt)
{
    public static AccountResponseDto FromDomain(Account account, BankConnection connection) =>
        new(
            account.Id,
            account.BankConnectionId,
            account.Type,
            account.Name,
            connection.BankName,
            connection.BankLogo,
            account.LastDigits,
            account.Balance,
            account.Currency,
            account.BranchName,
            connection.Status,
            connection.LastUpdatedAt);
}
