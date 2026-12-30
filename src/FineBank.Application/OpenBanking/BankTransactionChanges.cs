namespace FineBank.Application.OpenBanking;

public record BankTransactionChanges(
    IReadOnlyList<BankTransaction> AddedOrModified,
    IReadOnlyList<string> RemovedIds,
    string? Cursor,
    BankHistoryStatus History);
