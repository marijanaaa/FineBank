namespace FineBank.Application.OpenBanking;

public record LinkToken(string Value, DateTimeOffset ExpiresAt)
{
    public override string ToString() => nameof(LinkToken);
}
