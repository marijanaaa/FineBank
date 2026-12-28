using System.Threading.RateLimiting;

namespace FineBank.Presentation.WebApi.Configurations;

public static class RateLimitingExtensions
{
    public const string AccountRequestsPolicy = "account-requests";

    private const int DefaultRequestsPerHour = 20;

    public static IServiceCollection AddRequestLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AccountRequestsPolicy, context =>
            {
                var requestsPerHour = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimits:AccountRequestsPerHour", DefaultRequestsPerHour);

                return RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = requestsPerHour,
                        Window = TimeSpan.FromHours(1)
                    });
            });
        });
}
