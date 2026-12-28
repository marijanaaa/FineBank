namespace FineBank.Domain.Models.Accounts;

public class Account
{
    public const int BranchNameMaximumLength = 100;

    private Account(
        Guid id,
        Guid userId,
        Guid bankConnectionId,
        string providerAccountId,
        string name,
        string? lastDigits,
        AccountType type)
    {
        Id = id;
        UserId = userId;
        BankConnectionId = bankConnectionId;
        ProviderAccountId = providerAccountId;
        Name = name;
        LastDigits = lastDigits;
        Type = type;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public Guid BankConnectionId { get; }

    public string ProviderAccountId { get; }

    public string Name { get; private set; }

    public string? LastDigits { get; private set; }

    public AccountType Type { get; private set; }

    /// <summary>For credit cards and loans, a positive balance is the amount owed.</summary>
    public decimal? Balance { get; private set; }

    public string? Currency { get; private set; }

    public string? BranchName { get; private set; }

    /// <summary>A removed account stays as a marker, so that the next update does not bring it back.</summary>
    public bool IsRemoved { get; private set; }

    public bool IsDebt => Type is AccountType.CreditCard or AccountType.Loan;

    public static Account Create(
        Guid userId,
        Guid bankConnectionId,
        string providerAccountId,
        string name,
        string? lastDigits,
        AccountType type,
        decimal? balance,
        string? currency) =>
        new(Guid.NewGuid(), userId, bankConnectionId, providerAccountId, name, lastDigits, type)
        {
            Balance = balance,
            Currency = currency
        };

    public bool IsSameBankAccount(string name, string? lastDigits) => Name == name && LastDigits == lastDigits;

    public void UpdateFromBank(string name, string? lastDigits, AccountType type, decimal? balance, string? currency)
    {
        Name = name;
        LastDigits = lastDigits;
        Type = type;
        Balance = balance;
        Currency = currency;
    }

    public void ChangeBranchName(string? branchName) =>
        BranchName = string.IsNullOrWhiteSpace(branchName) ? null : branchName.Trim();

    public void Remove()
    {
        IsRemoved = true;
        Balance = null;
        Currency = null;
        BranchName = null;
    }

    public void Restore(decimal? balance, string? currency)
    {
        IsRemoved = false;
        Balance = balance;
        Currency = currency;
    }
}
