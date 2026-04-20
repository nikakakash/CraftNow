using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace CraftNow.API.Infrastructure.ErrorHandling;

/// <summary>
/// Global exception handler: converts unhandled exceptions into RFC 7807
/// ProblemDetails responses with a correlation/trace id, while logging the
/// full exception server-side. Registered via AddProblemDetails + UseExceptionHandler
/// in Program.cs.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetails,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        _logger.LogError(
            exception,
            "Unhandled exception {ExceptionType} on {Method} {Path} (TraceId={TraceId})",
            exception.GetType().Name,
            httpContext.Request.Method,
            httpContext.Request.Path,
            traceId);

        var (status, title) = exception switch
        {
            ArgumentException            => (StatusCodes.Status400BadRequest, "Invalid request"),
            UnauthorizedAccessException  => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            KeyNotFoundException         => (StatusCodes.Status404NotFound, "Resource not found"),
            InvalidOperationException    => (StatusCodes.Status409Conflict, "Operation conflict"),
            NotImplementedException      => (StatusCodes.Status501NotImplemented, "Not implemented"),
            _                            => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Type = $"https://httpstatuses.io/{status}",
            Instance = httpContext.Request.Path,
        };

        // Only surface detail text in development to avoid leaking internals.
        var env = httpContext.RequestServices.GetService<IHostEnvironment>();
        if (env?.IsDevelopment() == true)
        {
            problem.Detail = exception.Message;
            problem.Extensions["exception"] = exception.GetType().FullName;
            problem.Extensions["stackTrace"] = exception.StackTrace;

            // Walk the inner-exception chain so the root cause is visible during dev.
            var chain = new List<object>();
            for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
            {
                chain.Add(new
                {
                    type = inner.GetType().FullName,
                    message = inner.Message,
                    stackTrace = inner.StackTrace
                });
            }
            if (chain.Count > 0) problem.Extensions["innerExceptions"] = chain;
        }

        problem.Extensions["traceId"] = traceId;
        problem.Extensions["requestId"] = httpContext.TraceIdentifier;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
