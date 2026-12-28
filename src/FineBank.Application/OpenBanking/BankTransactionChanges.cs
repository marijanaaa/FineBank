namespace FineBank.Application.OpenBanking;

/// <param name="AddedOrModified">New and changed transactions, oldest change first.</param>
/// <param name="RemovedIds">Provider IDs of transactions that no longer exist.</param>
/// <param name="Cursor">Where the next update starts. Empty while the bank prepares the data.</param>
/// <param name="History">How much of the history the bank has prepared.</param>
public record BankTransactionChanges(
    IReadOnlyList<BankTransaction> AddedOrModified,
    IReadOnlyList<string> RemovedIds,
    string? Cursor,
    BankHistoryStatus History);
