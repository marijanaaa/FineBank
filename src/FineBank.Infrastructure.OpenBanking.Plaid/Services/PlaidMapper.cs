using FineBank.Application.OpenBanking;
using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Bills;
using FineBank.Domain.Models.Transactions;
using FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Services;

public static class PlaidMapper
{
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

    public static BankRecurringOutflow ToBankRecurringOutflow(PlaidRecurringStream stream) =>
        new(
            stream.AccountId,
            stream.StreamId,
            string.IsNullOrWhiteSpace(stream.MerchantName) ? stream.Description : stream.MerchantName,
            ToFrequency(stream.Frequency),
            Math.Abs(stream.LastAmount.Amount),
            stream.PredictedNextDate!.Value,
            stream.LastDate,
            stream.TransactionIds.Count > 0 ? stream.TransactionIds[^1] : null);

    private static BillFrequency ToFrequency(string frequency) =>
        frequency switch
        {
            "WEEKLY" => BillFrequency.Weekly,
            "BIWEEKLY" => BillFrequency.Biweekly,
            "SEMI_MONTHLY" => BillFrequency.SemiMonthly,
            "MONTHLY" => BillFrequency.Monthly,
            "ANNUALLY" => BillFrequency.Annually,
            _ => BillFrequency.Unknown
        };

    private static TransactionCategory ToCategory(PlaidTransaction transaction)
    {
        var category = transaction.PersonalFinanceCategory;

        return (category?.Primary, category?.Detailed) switch
        {
            ("TRANSFER_IN" or "TRANSFER_OUT", _) => TransactionCategory.Transfer,
            (_, "LOAN_PAYMENTS_CREDIT_CARD_PAYMENT") => TransactionCategory.Transfer,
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
