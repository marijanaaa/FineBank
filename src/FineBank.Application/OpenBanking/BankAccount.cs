using FineBank.Domain.Models.Accounts;

namespace FineBank.Application.OpenBanking;

public record BankAccount(
    string ProviderAccountId,
    string Name,
    string? LastDigits,
    AccountType Type,
    decimal? Balance,
    string? Currency);
