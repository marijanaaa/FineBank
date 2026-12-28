using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Transactions.Responses;

/// <param name="Amount">Never negative. The type shows the direction: Debit is money out, Credit is money in.</param>
public record TransactionResponseDto(
    Guid Id,
    Guid AccountId,
    DateOnly Date,
    string Description,
    string? MerchantName,
    string? LogoUrl,
    TransactionCategory Category,
    AccountType PaymentMethod,
    TransactionType Type,
    TransactionStatus Status,
    string Receipt,
    decimal Amount,
    string? Currency)
{
    public static TransactionResponseDto FromDomain(Transaction transaction, Account account) =>
        new(
            transaction.Id,
            transaction.AccountId,
            transaction.Date,
            transaction.Description,
            transaction.MerchantName,
            transaction.LogoUrl,
            transaction.Category,
            account.Type,
            transaction.Amount < 0 ? TransactionType.Credit : TransactionType.Debit,
            transaction.IsPending ? TransactionStatus.Pending : TransactionStatus.Complete,
            transaction.Reference,
            Math.Abs(transaction.Amount),
            transaction.Currency);
}
