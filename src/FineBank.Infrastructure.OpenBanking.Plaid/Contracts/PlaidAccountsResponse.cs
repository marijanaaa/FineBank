namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidAccountsResponse(IReadOnlyList<PlaidAccount> Accounts);
