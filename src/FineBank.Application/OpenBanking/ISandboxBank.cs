namespace FineBank.Application.OpenBanking;

/// <summary>Test tools of the bank data provider. They replace the bank login window during development.</summary>
public interface ISandboxBank
{
    Task<string> CreatePublicTokenAsync(string username, CancellationToken cancellationToken);

    Task ExpireLoginAsync(string accessToken, CancellationToken cancellationToken);
}
