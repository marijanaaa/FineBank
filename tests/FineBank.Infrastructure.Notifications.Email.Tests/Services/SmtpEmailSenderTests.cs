using System.Text.Json;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

using FineBank.Application.Notifications;
using FineBank.Infrastructure.Notifications.Email.Configurations;
using FineBank.Infrastructure.Notifications.Email.Services;

using Microsoft.Extensions.Options;

namespace FineBank.Infrastructure.Notifications.Email.Tests.Services;

[TestFixture]
[TestOf(typeof(SmtpEmailSender))]
public class SmtpEmailSenderTests
{
    private const int SmtpPort = 1025;
    private const int WebPort = 8025;

    private readonly IContainer _mailbox = new ContainerBuilder("axllent/mailpit:v1.35")
        .WithPortBinding(SmtpPort, assignRandomHostPort: true)
        .WithPortBinding(WebPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(x => x.ForPort(WebPort).ForPath("/readyz")))
        .Build();

    [OneTimeSetUp]
    public Task StartMailbox() => _mailbox.StartAsync();

    [OneTimeTearDown]
    public async Task StopMailbox() => await _mailbox.DisposeAsync();

    [Test]
    public async Task Given_RunningMailbox_When_EmailIsSent_Then_ItArrivesUnchanged()
    {
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = _mailbox.Hostname,
            Port = _mailbox.GetMappedPublicPort(SmtpPort),
            FromAddress = "no-reply@finebank.local"
        }));
        var link = "https://app.test/reset-password#token=" + new string('a', 200);

        await sender.SendAsync(new EmailMessage("ana@example.com", "Reset", link), CancellationToken.None);

        using var client = new HttpClient();
        client.BaseAddress = new Uri($"http://{_mailbox.Hostname}:{_mailbox.GetMappedPublicPort(WebPort)}");
        using var message = JsonDocument.Parse(await client.GetStringAsync("/api/v1/message/latest"));
        Assert.That(message.RootElement.GetProperty("To")[0].GetProperty("Address").GetString(), Is.EqualTo("ana@example.com"));
        Assert.That(message.RootElement.GetProperty("Subject").GetString(), Is.EqualTo("Reset"));
        Assert.That(message.RootElement.GetProperty("Text").GetString()!.Trim(), Is.EqualTo(link));
    }

    [Test]
    public void Given_LoginAndServerWithoutTls_When_EmailIsSent_Then_ItIsRefused()
    {
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = _mailbox.Hostname,
            Port = _mailbox.GetMappedPublicPort(SmtpPort),
            FromAddress = "no-reply@finebank.local",
            Username = "user",
            Password = "password"
        }));

        Assert.ThrowsAsync<NotSupportedException>(
            () => sender.SendAsync(new EmailMessage("ana@example.com", "Reset", "Text"), CancellationToken.None));
    }
}
