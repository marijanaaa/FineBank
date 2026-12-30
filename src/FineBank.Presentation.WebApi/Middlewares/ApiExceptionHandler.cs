using FineBank.Domain.Exceptions;

using FluentValidation;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FineBank.Presentation.WebApi.Middlewares;

public class ApiExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            ValidationException validation => new HttpValidationProblemDetails(GetErrorsByField(validation))
            {
                Status = StatusCodes.Status400BadRequest
            },
            InvalidCredentialsException or UserNotLoggedInException => Create(StatusCodes.Status401Unauthorized, exception),
            EntityNotFoundException => Create(StatusCodes.Status404NotFound, exception),
            BankReconnectRequiredException or BankAccessLostException => Create(StatusCodes.Status409Conflict, exception),
            BankDataUnavailableException => Create(StatusCodes.Status502BadGateway, exception),
            EmailAlreadyRegisteredException or UsernameAlreadyTakenException => Create(StatusCodes.Status409Conflict, exception),
            DomainException => Create(StatusCodes.Status400BadRequest, exception),
            _ => null
        };

        if (problem is null)
            return false;

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });
    }

    private static ProblemDetails Create(int status, Exception exception) =>
        new() { Status = status, Detail = exception.Message };

    private static Dictionary<string, string[]> GetErrorsByField(ValidationException exception) =>
        exception.Errors
            .GroupBy(x => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(x.PropertyName))
            .ToDictionary(x => x.Key, x => x.Select(e => e.ErrorMessage).ToArray());
}
