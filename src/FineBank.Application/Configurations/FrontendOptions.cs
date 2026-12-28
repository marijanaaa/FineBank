using System.ComponentModel.DataAnnotations;

namespace FineBank.Application.Configurations;

public class FrontendOptions
{
    public const string SectionName = "Frontend";

    [Required, Url]
    public string BaseUrl { get; set; } = string.Empty;
}
