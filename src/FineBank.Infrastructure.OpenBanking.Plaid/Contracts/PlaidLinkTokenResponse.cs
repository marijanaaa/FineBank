namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidLinkTokenResponse(string LinkToken, DateTimeOffset Expiration);
