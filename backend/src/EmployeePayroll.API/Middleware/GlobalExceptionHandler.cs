using EmployeePayroll.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EmployeePayroll.API.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;

        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => ToCamelCase(e.PropertyName))
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Detail = "One or more validation errors occurred.",
                Type = "https://tools.ietf.org/html/rfc7807",
                Instance = httpContext.Request.Path
            };
            validationProblem.Extensions["traceId"] = traceId;
            validationProblem.Extensions["code"] = "validation_failed";

            _logger.LogWarning("Validation failed for {Path}: {Errors}", httpContext.Request.Path, errors);

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(validationProblem, cancellationToken);
            return true;
        }

        var (statusCode, title, code) = exception switch
        {
            NotFoundException nf => (StatusCodes.Status404NotFound, "Resource not found", nf.Code),
            BusinessRuleException br => (StatusCodes.Status422UnprocessableEntity, "Business rule violation", br.Code),
            ConflictException cf => (StatusCodes.Status409Conflict, "Resource conflict", cf.Code),
            ForbiddenException fb => (StatusCodes.Status403Forbidden, "Forbidden", fb.Code),
            UnauthorizedException ua => (StatusCodes.Status401Unauthorized, "Unauthorized", ua.Code),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "Malformed request", "bad_request"),
            _ => (StatusCodes.Status500InternalServerError, "Internal server error", "internal_server_error")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path} (TraceId: {TraceId})",
                httpContext.Request.Method, httpContext.Request.Path, traceId);
        }
        else
        {
            _logger.LogWarning("Handled domain/request exception {Code} ({StatusCode}) on {Path}: {Message}",
                code, statusCode, httpContext.Request.Path, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = statusCode >= 500
                ? "An unexpected error occurred. Please contact support with the traceId."
                : exception.Message,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = traceId;
        problemDetails.Extensions["code"] = code;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            return "general";
        }

        var parts = propertyName.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return string.Join('.', parts.Select(p =>
            char.ToLowerInvariant(p[0]) + (p.Length > 1 ? p[1..] : string.Empty)));
    }
}

