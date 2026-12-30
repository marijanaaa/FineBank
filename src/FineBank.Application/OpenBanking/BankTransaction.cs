using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.OpenBanking;

public record BankTransaction(string ProviderAccountId, string? PendingTransactionId, TransactionDetails Details);
