using FineBank.Application.Configurations;

using Microsoft.Extensions.Options;

namespace FineBank.Presentation.WebApi.Middlewares;

public class CrossSiteRequestMiddleware(RequestDelegate next, IOptions<FrontendOptions> frontendOptions)
{
    private readonly string _frontendOrigin =
        new Uri(frontendOptions.Value.BaseUrl).GetLeftPart(UriPartial.Authority);

    public Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        var origin = request.Headers.Origin.ToString();

        if (IsReadOnly(request.Method)
            || origin.Length == 0
            || IsSame(origin, _frontendOrigin)
            || IsSame(origin, $"{request.Scheme}://{request.Host}"))
            return next(context);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private static bool IsReadOnly(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private static bool IsSame(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
