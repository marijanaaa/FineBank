using System.Net;
using System.Net.Http.Json;

using FineBank.Domain.Models.Sessions.Repositories;
using FineBank.Infrastructure.DAL.PostgreSql.Context;
using FineBank.Infrastructure.DAL.PostgreSql.Repositories;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Auth;

[TestFixture]
public class PasswordResetTests : ApiTestBase
{
    private const string NewPassword = "a-completely-new-one";

    [Test]
    public async Task Given_ResetLink_When_ANewPasswordIsSet_Then_OnlyTheNewPasswordWorks()
    {
        await GivenRegisteredUserAsync();
        var token = await GivenPasswordResetTokenAsync();

        var response = await ResetPasswordAsync(token);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await LogInAsync()).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await LogInAsync(NewPassword)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_LoggedInUser_When_ThePasswordIsReset_Then_AllSessionsEnd()
    {
        await GivenLoggedInUserAsync();
        var token = await GivenPasswordResetTokenAsync();

        await ResetPasswordAsync(token);

        Assert.That((await GetMeAsync(Browser)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Given_UsedResetLink_When_ItIsUsedAgain_Then_ItIsRefused()
    {
        await GivenRegisteredUserAsync();
        var token = await GivenPasswordResetTokenAsync();
        await ResetPasswordAsync(token);

        var response = await ResetPasswordAsync(token);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("request a new one"));
    }

    [Test]
    public async Task Given_BlockedLogin_When_ThePasswordIsReset_Then_TheUserCanLogIn()
    {
        await GivenRegisteredUserAsync();
        for (var i = 0; i < 5; i++)
            await LogInAsync("wrong-password");
        var token = await GivenPasswordResetTokenAsync();

        await ResetPasswordAsync(token);

        Assert.That((await LogInAsync(NewPassword)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_ALookAlikeOfARegisteredEmail_When_ForgotPasswordIsCalled_Then_SendsToTheRealStoredAddress()
    {
        await GivenRegisteredUserAsync();
        var lookAlikeEmail = Email.Replace("user-", "u\u017Fer-"); // uppercases to the same letter as 's'
        var sentBefore = Api.Emails.SentTo(Email).Count;

        (await Browser.PostAsJsonAsync("/api/auth/forgot-password", new { email = lookAlikeEmail }))
            .EnsureSuccessStatusCode();

        Assert.That(() => Api.Emails.SentTo(Email).Count, Is.EqualTo(sentBefore + 1).After(5000, 20));
        Assert.That(Api.Emails.SentTo(lookAlikeEmail), Is.Empty);
    }

    [Test]
    public async Task Given_UnknownEmail_When_ForgotPasswordIsCalled_Then_ReturnsTheSameResponse()
    {
        await GivenRegisteredUserAsync();
        var known = await Browser.PostAsJsonAsync("/api/auth/forgot-password", new { email = Email });

        var unknown = await Browser.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@example.com" });

        Assert.That(unknown.StatusCode, Is.EqualTo(HttpStatusCode.Accepted).And.EqualTo(known.StatusCode));
        Assert.That(
            await unknown.Content.ReadAsStringAsync(),
            Is.EqualTo(await known.Content.ReadAsStringAsync()));
    }

    [Test]
    public async Task Given_ErrorWhileEndingSessions_When_ThePasswordIsReset_Then_TheOldPasswordStays()
    {
        await GivenRegisteredUserAsync();
        await using var api = Api.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddScoped<ISessionRepository, FailingSessionRepository>()));
        using var browser = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await GivenPasswordResetTokenAsync();

        var response = await ResetPasswordAsync(token, browser);

        Assert.That(FailingSessionRepository.WasCalled, Is.True);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That((await LogInAsync()).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private Task<HttpResponseMessage> ResetPasswordAsync(string token, HttpClient? browser = null) =>
        (browser ?? Browser).PostAsJsonAsync("/api/auth/reset-password", new { email = Email, token, newPassword = NewPassword });

    public class FailingSessionRepository(FineBankDbContext dbContext) : SessionRepository(dbContext), ISessionRepository
    {
        public static bool WasCalled { get; private set; }

        Task ISessionRepository.RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken)
        {
            WasCalled = true;
            throw new InvalidOperationException("Test failure");
        }
    }
}
