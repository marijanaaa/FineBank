using FineBank.Application.Notifications;
using FineBank.Infrastructure.Notifications.Email.Services;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FineBank.Infrastructure.Notifications.Email.Configurations;

public static class EmailModule
{
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IEmailLimiter, EmailLimiter>();
        services.AddTransient<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
