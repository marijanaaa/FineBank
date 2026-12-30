using System.Threading.RateLimiting;

namespace FineBank.Presentation.WebApi.Configurations;

public static class RateLimitingExtensions
{
    public const string AccountRequestsPolicy = "account-requests";

    public const string LoginAttemptsPolicy = "login-attempts";

    private const int DefaultRequestsPerHour = 20;

    private const int DefaultLoginAttemptsPerFiveMinutes = 20;

    public static IServiceCollection AddRequestLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AccountRequestsPolicy, context =>
            {
                var requestsPerHour = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimits:AccountRequestsPerHour", DefaultRequestsPerHour);

                return RateLimitPartition.GetFixedWindowLimiter(
                    RemoteIpAddress(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = requestsPerHour,
                        Window = TimeSpan.FromHours(1)
                    });
            });
            options.AddPolicy(LoginAttemptsPolicy, context =>
            {
                var attemptsPerFiveMinutes = context.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimits:LoginAttemptsPerFiveMinutes", DefaultLoginAttemptsPerFiveMinutes);

                return RateLimitPartition.GetSlidingWindowLimiter(
                    RemoteIpAddress(context),
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = attemptsPerFiveMinutes,
                        Window = TimeSpan.FromMinutes(5),
                        SegmentsPerWindow = 5
                    });
            });
        });

    private static string RemoteIpAddress(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
