using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyKids.Api.Domain.Exceptions;

namespace MyKids.Api.Common.Errors;

/// <summary>
/// Converts exceptions into RFC 9457 problem details. Expected errors keep their message;
/// unexpected ones are logged and returned as a generic 500 without internal details.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request was cancelled by the client");
            return true;
        }

        var (status, title, detail) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            logger.LogInformation("Request failed with {StatusCode}: {Message}", status, exception.Message);
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            }
        });
    }

    private static (int Status, string Title, string? Detail) Map(Exception exception) => exception switch
    {
        NotFoundException e => (StatusCodes.Status404NotFound, "Not Found", e.Message),
        ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Message),
        BusinessRuleException e => (StatusCodes.Status409Conflict, "Business rule violated", e.Message),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflict",
            "The resource was changed by another request. Please reload and try again."),
        FluentValidation.ValidationException e => (StatusCodes.Status400BadRequest, "Validation failed",
            string.Join(" ", e.Errors.Select(x => x.ErrorMessage))),
        BadHttpRequestException e => (e.StatusCode, "Bad Request", e.Message),
        _ => (StatusCodes.Status500InternalServerError, "Internal Server Error",
            "An unexpected error occurred. Use the traceId when reporting this problem.")
    };
}
