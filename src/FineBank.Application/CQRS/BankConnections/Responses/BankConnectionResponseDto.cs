using FineBank.Domain.Models.BankConnections;

namespace FineBank.Application.CQRS.BankConnections.Responses;

public record BankConnectionResponseDto(
    Guid Id,
    string BankName,
    string? BankLogo,
    BankConnectionStatus Status,
    DateTimeOffset? LastUpdatedAt,
    bool HasLastUpdateFailed)
{
    public static BankConnectionResponseDto FromDomain(BankConnection connection) =>
        new(
            connection.Id,
            connection.BankName,
            connection.BankLogo,
            connection.Status,
            connection.LastUpdatedAt,
            connection.HasLastUpdateFailed);
}
