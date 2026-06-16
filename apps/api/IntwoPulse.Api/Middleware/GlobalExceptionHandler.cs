using System.Diagnostics;
using IntwoPulse.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace IntwoPulse.Api.Middleware;

public sealed partial class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        if (exception is AdminConsentRequiredException consent)
        {
            LogAdminConsentRequired(consent.CustomerId, consent.CustomerName, traceId);

            var consentProblem = new ProblemDetails
            {
                Type = "https://intwo.cloud/errors/admin-consent-required",
                Title = "Admin consent required",
                Status = StatusCodes.Status403Forbidden,
                Detail = consent.Message,
                Instance = httpContext.Request.Path,
                Extensions =
                {
                    ["traceId"] = traceId,
                    ["customerId"] = consent.CustomerId,
                    ["customerName"] = consent.CustomerName,
                    ["errorCode"] = "AdminConsentRequired",
                },
            };

            httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
            await httpContext.Response.WriteAsJsonAsync(consentProblem, cancellationToken);
            return true;
        }

        LogUnhandledException(exception, traceId);

        var problem = new ProblemDetails
        {
            Type = "https://httpstatuses.io/500",
            Title = "An unexpected error occurred.",
            Status = StatusCodes.Status500InternalServerError,
            Detail = "Something went wrong on our side. Please try again later and quote the tracking id if you contact support.",
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["traceId"] = traceId,
            },
        };

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Admin consent required for customer {CustomerName} ({CustomerId}). TraceId={TraceId}")]
    private partial void LogAdminConsentRequired(Guid customerId, string customerName, string traceId);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Unhandled exception. TraceId={TraceId}")]
    private partial void LogUnhandledException(Exception exception, string traceId);
}
