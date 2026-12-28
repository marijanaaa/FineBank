namespace FineBank.Application.CQRS.BankConnections.Responses;

public record LinkTokenResponseDto(string LinkToken, DateTimeOffset ExpiresAt)
{
    public override string ToString() => nameof(LinkTokenResponseDto);
}
