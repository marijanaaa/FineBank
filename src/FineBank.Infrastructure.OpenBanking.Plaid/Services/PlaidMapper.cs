using FineBank.Application.OpenBanking;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Transactions;
using FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Services;

public static class PlaidMapper
{
    /// <summary>Returns nothing for account types that FineBank does not support.</summary>
    public static BankAccount? ToBankAccount(PlaidAccount account)
    {
        AccountType? type = account.Type switch
        {
            "depository" => account.Subtype is "savings" or "money market" or "cd" or "hsa"
                ? AccountType.Savings
                : AccountType.Checking,
            "credit" => AccountType.CreditCard,
            "loan" => AccountType.Loan,
            "investment" or "brokerage" => AccountType.Investment,
            _ => null
        };

        return type is null
            ? null
            : new BankAccount(
                account.AccountId,
                account.Name,
                account.Mask,
                type.Value,
                account.Balances.Current,
                account.Balances.IsoCurrencyCode);
    }

    public static BankTransaction ToBankTransaction(PlaidTransaction transaction) =>
        new(
            transaction.AccountId,
            transaction.PendingTransactionId,
            new TransactionDetails(
                transaction.TransactionId,
                transaction.Date,
                transaction.Name,
                transaction.MerchantName,
                transaction.LogoUrl,
                transaction.Amount,
                transaction.IsoCurrencyCode,
                ToCategory(transaction),
                transaction.Pending));

    private static TransactionCategory ToCategory(PlaidTransaction transaction)
    {
        var category = transaction.PersonalFinanceCategory;

        return (category?.Primary, category?.Detailed) switch
        {
            ("TRANSFER_IN" or "TRANSFER_OUT", _) => TransactionCategory.Transfer,
            (_, "LOAN_PAYMENTS_CREDIT_CARD_PAYMENT") => TransactionCategory.Transfer,
            // The loan account receives the payment that already counts as an expense of the paying account.
            ("LOAN_PAYMENTS", _) when transaction.Amount < 0 => TransactionCategory.Transfer,
            (_, "LOAN_PAYMENTS_MORTGAGE_PAYMENT") => TransactionCategory.Housing,
            ("RENT_AND_UTILITIES" or "HOME_IMPROVEMENT", _) => TransactionCategory.Housing,
            ("FOOD_AND_DRINK", _) => TransactionCategory.Food,
            ("TRANSPORTATION" or "TRAVEL", _) => TransactionCategory.Transportation,
            ("ENTERTAINMENT", _) => TransactionCategory.Entertainment,
            ("GENERAL_MERCHANDISE" or "PERSONAL_CARE", _) => TransactionCategory.Shopping,
            ("INCOME", _) when transaction.Amount < 0 => TransactionCategory.Income,
            _ => TransactionCategory.Others
        };
    }
}
