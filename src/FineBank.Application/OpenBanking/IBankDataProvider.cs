namespace FineBank.Application.OpenBanking;

public interface IBankDataProvider
{
    Task<LinkToken> CreateLinkTokenAsync(Guid userId, string? accessToken, CancellationToken cancellationToken);

    Task<BankAccess> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken);

    Task<Bank> GetBankAsync(string accessToken, CancellationToken cancellationToken);

    Task<IReadOnlyList<BankAccount>> GetAccountsAsync(string accessToken, CancellationToken cancellationToken);

    Task<BankTransactionChanges> GetTransactionChangesAsync(
        string accessToken, string? cursor, CancellationToken cancellationToken);

    Task<IReadOnlyList<BankRecurringOutflow>> GetRecurringOutflowsAsync(
        string accessToken, CancellationToken cancellationToken);

    Task EndAccessAsync(string accessToken, CancellationToken cancellationToken);
}
