namespace FineBank.Domain.Models.Transactions;

public enum TransactionCategory
{
    Housing,
    Food,
    Transportation,
    Entertainment,
    Shopping,
    Others,
    Income,

    /// <summary>Transfers and credit card payments. They count as neither revenue nor expenses.</summary>
    Transfer
}
