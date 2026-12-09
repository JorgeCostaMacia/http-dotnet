using JorgeCostaMacia.DDD.Exception.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace JorgeCostaMacia.Http.Exception.Serilog.Infrastructure;

/// <summary>
/// Logs every unhandled exception that reaches the exception handling pipeline, enriched with
/// aggregate metadata (for a <see cref="DomainException"/>) and the authenticated user's name.
/// Register it from the host's <c>Program</c> with <c>AddExceptionHandler&lt;ExceptionHandler&gt;()</c>.
/// </summary>
/// <remarks>
/// Always returns <see langword="false"/>, since this handler only logs as a side effect and
/// never produces the response itself. The status code is already set when this handler runs: the
/// exception handler middleware applies the <c>StatusCodeSelector</c> of
/// <c>ExceptionHandlerOptionsExtensions.WithDefaultStatusCodes</c> before it calls the
/// <see cref="IExceptionHandler"/> chain, and <c>IProblemDetailsService</c> writes the body after it.
/// The aggregate properties are pushed for every exception
/// (null for a non-<see cref="DomainException"/>) on purpose, so every log entry carries a consistent
/// schema.
/// </remarks>
public sealed class ExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ExceptionHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExceptionHandler"/> class.
    /// </summary>
    /// <param name="logger">The logger used to record each unhandled exception.</param>
    public ExceptionHandler(ILogger<ExceptionHandler> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Logs the exception with the message <c>RequestFail</c>: at <see cref="LogLevel.Warning"/> for
    /// known/expected exception types (<see cref="DomainException"/>, <see cref="BadHttpRequestException"/>,
    /// or <see cref="FluentValidation.ValidationException"/>), or at <see cref="LogLevel.Error"/> for any
    /// other (unexpected) exception. One message with the level as the outcome, as the bus logs
    /// <c>HandlerFailed</c>.
    /// </summary>
    /// <param name="httpContext">The <see cref="HttpContext"/> for the failed request.</param>
    /// <param name="exception">The unhandled exception being logged.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns><see langword="false"/>, always.</returns>
    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        System.Exception exception,
        CancellationToken cancellationToken
    )
    {
        DomainException? domainEx = exception as DomainException;

        using (LogContext.PushProperty("ExceptionAggregateId", domainEx?.AggregateId))
        using (LogContext.PushProperty("ExceptionAggregateCode", domainEx?.AggregateCode))
        using (LogContext.PushProperty("ExceptionAggregateType", domainEx?.AggregateType))
        using (LogContext.PushProperty("UserName", httpContext.User?.Identity?.Name ?? "anonymous"))
        {
            if (exception is DomainException or BadHttpRequestException or FluentValidation.ValidationException)
            {
                _logger.LogWarning(exception, "RequestFail");
            }
            else
            {
                _logger.LogError(exception, "RequestFail");
            }
        }

        return ValueTask.FromResult(false);
    }
}
