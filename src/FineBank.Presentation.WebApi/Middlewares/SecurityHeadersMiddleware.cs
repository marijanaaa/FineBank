namespace FineBank.Presentation.WebApi.Middlewares;

public class SecurityHeadersMiddleware(RequestDelegate next)
{
    private const string SwaggerPathPrefix = "/swagger";

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone()";

        if (!context.Request.Path.StartsWithSegments(SwaggerPathPrefix))
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

        return next(context);
    }
}
