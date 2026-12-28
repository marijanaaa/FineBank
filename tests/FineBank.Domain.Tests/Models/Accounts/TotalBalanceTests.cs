using FineBank.Domain.Models.Accounts;

namespace FineBank.Domain.Tests.Models.Accounts;

[TestFixture]
[TestOf(typeof(TotalBalance))]
public class TotalBalanceTests
{
    [Test]
    public void Given_AssetsAndDebts_When_Calculated_Then_DebtsAreSubtracted()
    {
        var total = TotalBalance.Calculate(
        [
            CreateAccount(AccountType.Checking, 100),
            CreateAccount(AccountType.Savings, 200),
            CreateAccount(AccountType.Investment, 300),
            CreateAccount(AccountType.CreditCard, 50),
            CreateAccount(AccountType.Loan, 25.50m)
        ]);

        Assert.That(total, Is.EqualTo(524.50m));
    }

    [Test]
    public void Given_OverpaidCreditCard_When_Calculated_Then_ItAddsToTheTotal()
    {
        var total = TotalBalance.Calculate(
            [CreateAccount(AccountType.Checking, 100), CreateAccount(AccountType.CreditCard, -20)]);

        Assert.That(total, Is.EqualTo(120));
    }

    [Test]
    public void Given_MissingForeignOrRemovedBalances_When_Calculated_Then_TheyAreLeftOut()
    {
        var removed = CreateAccount(AccountType.Checking, 1000);
        removed.Remove();

        var total = TotalBalance.Calculate(
        [
            CreateAccount(AccountType.Checking, 100),
            CreateAccount(AccountType.Checking, null),
            CreateAccount(AccountType.Checking, 500, "EUR"),
            CreateAccount(AccountType.Checking, 500, null),
            removed
        ]);

        Assert.That(total, Is.EqualTo(100));
    }

    private static Account CreateAccount(AccountType type, decimal? balance, string? currency = "USD") =>
        Account.Create(Guid.NewGuid(), Guid.NewGuid(), "account", "Account", "1000", type, balance, currency);
}
