namespace FineBank.Application.OpenBanking;

public interface ISandboxBank
{
    Task<string> CreatePublicTokenAsync(string username, CancellationToken cancellationToken);

    Task ExpireLoginAsync(string accessToken, CancellationToken cancellationToken);
}
