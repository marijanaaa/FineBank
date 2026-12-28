using FineBank.Application.OpenBanking;
using FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Services;

public class PlaidSandboxBank(PlaidClient client) : ISandboxBank
{
    private const string FirstPlatypusBank = "ins_109508";

    // The default test user needs exactly this password. The other test users accept any password.
    private const string Password = "pass_good";

    public async Task<string> CreatePublicTokenAsync(string username, CancellationToken cancellationToken)
    {
        var response = await client.PostAsync<PlaidPublicTokenResponse>(
            "/sandbox/public_token/create",
            new
            {
                InstitutionId = FirstPlatypusBank,
                InitialProducts = new[] { "transactions" },
                Options = new
                {
                    OverrideUsername = username,
                    OverridePassword = Password,
                    Transactions = new { DaysRequested = PlaidBankDataProvider.DaysOfHistory }
                }
            },
            cancellationToken);
        return response.PublicToken;
    }

    public Task ExpireLoginAsync(string accessToken, CancellationToken cancellationToken) =>
        client.PostAsync<PlaidEmptyResponse>(
            "/sandbox/item/reset_login", new { AccessToken = accessToken }, cancellationToken);
}
