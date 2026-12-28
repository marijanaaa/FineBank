namespace FineBank.Application.OpenBanking;

public interface IBankDataProvider
{
    /// <summary>With an access token, the link token renews that connection instead of creating a new one.</summary>
    Task<LinkToken> CreateLinkTokenAsync(Guid userId, string? accessToken, CancellationToken cancellationToken);

    Task<BankAccess> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken);

    Task<Bank> GetBankAsync(string accessToken, CancellationToken cancellationToken);

    Task<IReadOnlyList<BankAccount>> GetAccountsAsync(string accessToken, CancellationToken cancellationToken);

    /// <summary>Without a cursor, returns the full history.</summary>
    Task<BankTransactionChanges> GetTransactionChangesAsync(
        string accessToken, string? cursor, CancellationToken cancellationToken);

    Task EndAccessAsync(string accessToken, CancellationToken cancellationToken);
}
