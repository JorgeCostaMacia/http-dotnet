using System.Security.Claims;
using JorgeCostaMacia.Http.Serilog.Infrastructure.Middlewares;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace JorgeCostaMacia.Http.Serilog.Tests.Infrastructure.Middlewares;

public sealed class EnrichAuthenticationMiddlewareTests
{
    private static async Task<LogEvent> Logged(HttpContext httpContext)
    {
        CaptureSink sink = new CaptureSink();
        Logger logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
        EnrichAuthenticationMiddleware middleware = new EnrichAuthenticationMiddleware(context =>
        {
            logger.Information("Endpoint reached");

            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(httpContext);

        return Assert.Single(sink.Events);
    }

    [Fact]
    public async Task InvokeAsync_WithAnAnonymousUser_PushesAnonymous()
    {
        LogEvent logEvent = await Logged(new DefaultHttpContext());

        Assert.Equal("anonymous", ((ScalarValue)logEvent.Properties["UserName"]).Value);
    }

    [Fact]
    public async Task InvokeAsync_WithAnAuthenticatedUser_PushesItsName()
    {
        DefaultHttpContext httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                new Claim[] { new Claim(ClaimTypes.Name, "ana") },
                "Test"));

        LogEvent logEvent = await Logged(httpContext);

        Assert.Equal("ana", ((ScalarValue)logEvent.Properties["UserName"]).Value);
    }

    private sealed class CaptureSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new List<LogEvent>();

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
