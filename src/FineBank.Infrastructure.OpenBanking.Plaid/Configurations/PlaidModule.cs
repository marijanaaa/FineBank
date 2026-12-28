using FineBank.Application.OpenBanking;
using FineBank.Infrastructure.OpenBanking.Plaid.Services;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Configurations;

public static class PlaidModule
{
    // Only the Sandbox may be used, so the address is not configurable.
    private static readonly Uri _sandboxAddress = new("https://sandbox.plaid.com");

    public static IServiceCollection AddPlaid(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PlaidOptions>()
            .Bind(configuration.GetSection(PlaidOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<PlaidClient>((provider, client) =>
            {
                var options = provider.GetRequiredService<IOptions<PlaidOptions>>().Value;
                client.BaseAddress = _sandboxAddress;
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.Add(PlaidClient.ClientIdHeader, options.ClientId);
                client.DefaultRequestHeaders.Add(PlaidClient.SecretHeader, options.Secret);
            })
            .RedactLoggedHeaders([PlaidClient.ClientIdHeader, PlaidClient.SecretHeader]);

        services.AddTransient<IBankDataProvider, PlaidBankDataProvider>();
        services.AddTransient<ISandboxBank, PlaidSandboxBank>();

        return services;
    }
}
