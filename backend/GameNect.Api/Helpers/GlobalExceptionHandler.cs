using GameNect.Api.Helpers;
using GameNect.Api.Models.Enums;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GameNect.Api.Exceptions;

public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception is ApiException apiException
            ? apiException.ErrorType switch
            {
                ExceptionError.BadRequest =>
                    (400, "Bad Request", apiException.Message),

                ExceptionError.Unauthorized =>
                    (401, "Unauthorized", apiException.Message),

                ExceptionError.Forbidden =>
                    (403, "Forbidden", apiException.Message),

                ExceptionError.NotFound =>
                    (404, "Not Found", apiException.Message),

                ExceptionError.Conflict =>
                    (409, "Conflict", apiException.Message),

                _ => (
                    500,
                    "Internal Server Error",
                    "Si è verificato un errore interno. Riprova più tardi."
                )
            }
            : (
                500,
                "Internal Server Error",
                "Si è verificato un errore interno. Riprova più tardi."
            );

        if (statusCode >= 500)
            logger.LogError(
                exception,
                "Errore non gestito durante {Method} {Path}. TraceId: {TraceId}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier
            );
        else
            logger.LogWarning(
                "Errore HTTP {StatusCode} durante {Method} {Path}: {Detail}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path,
                detail
            );

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            cancellationToken
        );

        return true;
    }
}