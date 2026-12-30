namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidBalances(decimal? Current, string? IsoCurrencyCode);
