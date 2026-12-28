using System.ComponentModel.DataAnnotations;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Configurations;

public class PlaidOptions
{
    public const string SectionName = "Plaid";

    [Required(ErrorMessage = "Plaid:ClientId is missing. See \"Plaid keys\" in README.md.")]
    public string ClientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Plaid:Secret is missing. See \"Plaid keys\" in README.md.")]
    public string Secret { get; set; } = string.Empty;
}
