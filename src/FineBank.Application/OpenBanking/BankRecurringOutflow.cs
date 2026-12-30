using FineBank.Domain.Models.Bills;

namespace FineBank.Application.OpenBanking;

public record BankRecurringOutflow(
    string ProviderAccountId,
    string ProviderStreamId,
    string Name,
    BillFrequency Frequency,
    decimal Amount,
    DateOnly NextDueDate,
    DateOnly LastChargeDate,
    string? LatestProviderTransactionId);
