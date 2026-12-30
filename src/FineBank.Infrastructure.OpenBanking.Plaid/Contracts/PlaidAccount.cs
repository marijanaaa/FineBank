namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidAccount(
    string AccountId, string Name, string? Mask, string Type, string? Subtype, PlaidBalances Balances);
