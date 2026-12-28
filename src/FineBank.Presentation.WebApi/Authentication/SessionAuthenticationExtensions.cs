using System.Security.Claims;

using FineBank.Application.Identity;
using FineBank.Domain.Models.Sessions;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace FineBank.Presentation.WebApi.Authentication;

public static class SessionAuthenticationExtensions
{
    public const string CookieName = "__Host-FineBank";

    public const string SessionIdClaim = "session_id";

    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;

    public static IServiceCollection AddSessionAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(Scheme).AddCookie(Scheme, options =>
        {
            options.Cookie.Name = CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = Session.MaximumDuration;
            options.SlidingExpiration = false;

            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            options.Events.OnValidatePrincipal = ValidateSessionAsync;
        });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

        return services;
    }

    public static Task SignInToSessionAsync(this HttpContext context, Guid userId, Guid sessionId, bool keepSignedIn) =>
        context.SignInAsync(
            Scheme,
            CreatePrincipal(userId, sessionId),
            new AuthenticationProperties { IsPersistent = keepSignedIn });

    public static string CreateSessionToken(this HttpContext context, Guid userId, Guid sessionId)
    {
        var options = context.RequestServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(Scheme);
        var ticket = new AuthenticationTicket(CreatePrincipal(userId, sessionId), Scheme);
        return options.TicketDataFormat.Protect(ticket);
    }

    public static Task SignOutOfSessionAsync(this HttpContext context) => context.SignOutAsync(Scheme);

    private static ClaimsPrincipal CreatePrincipal(Guid userId, Guid sessionId) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(SessionIdClaim, sessionId.ToString())
            ],
            Scheme));

    private static async Task ValidateSessionAsync(CookieValidatePrincipalContext context)
    {
        var validator = context.HttpContext.RequestServices.GetRequiredService<ISessionValidator>();

        if (Guid.TryParse(context.Principal?.FindFirstValue(SessionIdClaim), out var sessionId)
            && await validator.ValidateAsync(sessionId, context.HttpContext.RequestAborted))
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutOfSessionAsync();
    }
}
