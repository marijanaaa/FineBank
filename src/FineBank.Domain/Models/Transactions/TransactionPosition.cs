namespace FineBank.Domain.Models.Transactions;

/// <summary>The last transaction of a page. The next page starts after it.</summary>
public record TransactionPosition(DateOnly Date, Guid Id);
