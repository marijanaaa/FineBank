namespace FineBank.Domain.Models.Accounts;

public static class TotalBalance
{
    public const string Currency = "USD";

    public static decimal Calculate(IEnumerable<Account> accounts) =>
        accounts
            .Where(x => !x.IsRemoved && x.Currency == Currency)
            .Sum(x => (x.IsDebt ? -x.Balance : x.Balance) ?? 0);
}
