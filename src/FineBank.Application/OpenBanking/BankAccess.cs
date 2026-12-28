namespace FineBank.Application.OpenBanking;

public record BankAccess(string ItemId, string AccessToken)
{
    public override string ToString() => nameof(BankAccess);
}
