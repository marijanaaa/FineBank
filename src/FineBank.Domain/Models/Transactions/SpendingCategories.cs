namespace FineBank.Domain.Models.Transactions;

public static class SpendingCategories
{
    public static readonly IReadOnlyList<TransactionCategory> All =
    [
        TransactionCategory.Housing,
        TransactionCategory.Food,
        TransactionCategory.Transportation,
        TransactionCategory.Entertainment,
        TransactionCategory.Shopping,
        TransactionCategory.Others
    ];
}
