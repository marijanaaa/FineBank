using System.Text.Json.Serialization;

using FineBank.Application.CQRS.Users.Commands.LogIn;
using FineBank.Presentation.WebApi.Authentication;

using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

using Wolverine;

namespace FineBank.Presentation.WebApi.OpenApi;

public static class SwaggerExtensions
{
    private const string TokenPath = "/api/auth/token";

    private const string SecuritySchemeName = "FineBank login";

    private const string BearerPrefix = "Bearer ";

    private const string HideClientFieldsStyle =
        """
        <style>
            .auth-container div:has(> label[for^="client_id"]),
            .auth-container div:has(> label[for^="client_secret"]),
            .auth-container div:has(> label[for="password_type"]) { display: none; }
        </style>
        """;

    public static IServiceCollection AddSwagger(this IServiceCollection services) =>
        services.AddEndpointsApiExplorer().AddSwaggerGen(options =>
        {
            options.SupportNonNullableReferenceTypes();
            options.SchemaFilter<RequiredResponsePropertiesFilter>();
            options.OperationFilter<UnauthorizedResponseFilter>();
            options.AddSecurityDefinition(SecuritySchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Enter your email address as the username.",
                Flows = new OpenApiOAuthFlows
                {
                    Password = new OpenApiOAuthFlow
                    {
                        TokenUrl = new Uri(TokenPath, UriKind.Relative),
                        Scopes = new Dictionary<string, string>()
                    }
                }
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SecuritySchemeName, document)] = []
            });
        });

    public static void UseSwaggerWithLogin(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options => options.HeadContent = HideClientFieldsStyle);

        app.Use((context, next) =>
        {
            var authorization = context.Request.Headers.Authorization.ToString();
            if (authorization.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
                context.Request.Headers.Cookie =
                    $"{SessionAuthenticationExtensions.CookieName}={authorization[BearerPrefix.Length..].Trim()}";

            return next(context);
        });
    }

    public static void MapSwaggerLogin(this WebApplication app) =>
        app.MapPost(TokenPath, LogInAsync)
            .AllowAnonymous()
            .DisableAntiforgery()
            .ExcludeFromDescription();

    private static async Task<IResult> LogInAsync(
        [FromForm] string? username,
        [FromForm] string? password,
        HttpContext context,
        IMessageBus messageBus,
        CancellationToken cancellationToken)
    {
        var command = new LogInCommand(username ?? "", password ?? "", KeepSignedIn: false);
        var result = await messageBus.InvokeAsync<LogInResult>(command, cancellationToken);
        return Results.Ok(new TokenResponse(context.CreateSessionToken(result.User.Id, result.SessionId)));
    }

    private record TokenResponse([property: JsonPropertyName("access_token")] string AccessToken)
    {
        [JsonPropertyName("token_type")]
        public string TokenType => "Bearer";
    }
}
