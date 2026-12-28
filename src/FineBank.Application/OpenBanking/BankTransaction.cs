using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.OpenBanking;

/// <param name="PendingTransactionId">The pending transaction that this posted transaction replaces.</param>
public record BankTransaction(string ProviderAccountId, string? PendingTransactionId, TransactionDetails Details);
