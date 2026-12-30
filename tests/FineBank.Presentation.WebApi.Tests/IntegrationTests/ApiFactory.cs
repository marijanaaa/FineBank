using System.Collections.Concurrent;

using FineBank.Application.Notifications;
using FineBank.Application.OpenBanking;
using FineBank.Presentation.WebApi.BackgroundJobs;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests;

public class ApiFactory(
    string connectionString,
    int accountRequestsPerHour = 10_000,
    int loginAttemptsPerFiveMinutes = 10_000,
    bool isSwaggerEnabled = false)
    : WebApplicationFactory<Program>
{
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public CapturingEmailSender Emails { get; } = new();

    public FakeBank Bank { get; } = new();

    public HttpClient CreateBrowser() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:FineBank", connectionString);
        builder.UseSetting("RateLimits:AccountRequestsPerHour", accountRequestsPerHour.ToString());
        builder.UseSetting("RateLimits:LoginAttemptsPerFiveMinutes", loginAttemptsPerFiveMinutes.ToString());
        builder.UseSetting("Swagger:Enabled", isSwaggerEnabled.ToString());
        builder.UseSetting("Plaid:ClientId", "test");
        builder.UseSetting("Plaid:Secret", "test");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IEmailSender>(Emails);
            services.AddSingleton<IBankDataProvider>(Bank);
            services.AddSingleton<ISandboxBank>(Bank);

            services.Remove(services.Single(x => x.ImplementationType == typeof(BankUpdateScheduler)));
        });
    }

    public class CapturingEmailSender : IEmailSender
    {
        private readonly ConcurrentQueue<EmailMessage> _messages = new();

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            _messages.Enqueue(message);
            return Task.CompletedTask;
        }

        public IReadOnlyList<EmailMessage> SentTo(string address) => _messages.Where(x => x.To == address).ToList();
    }
}
