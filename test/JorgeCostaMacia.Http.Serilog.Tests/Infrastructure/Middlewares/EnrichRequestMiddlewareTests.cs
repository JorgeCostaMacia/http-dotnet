using System.Text;
using JorgeCostaMacia.Http.Serilog.Infrastructure.Middlewares;
using JorgeCostaMacia.Http.Serilog.Tests.Support;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace JorgeCostaMacia.Http.Serilog.Tests.Infrastructure.Middlewares;

public sealed class EnrichRequestMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithAJsonBody_ReadsItThenRewindsSoTheEndpointCanReadIt()
    {
        bool nextCalled = false;
        EnrichRequestMiddleware middleware = new EnrichRequestMiddleware(context =>
        {
            nextCalled = true;

            return Task.CompletedTask;
        });
        DefaultHttpContext httpContext = new DefaultHttpContext();
        byte[] payload = Encoding.UTF8.GetBytes("{\"name\":\"pepe\"}");
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.ContentLength = payload.Length;
        httpContext.Request.Body = new MemoryStream(payload);

        await middleware.InvokeAsync(httpContext);

        Assert.True(nextCalled);
        // the body was read for enrichment but rewound, so the endpoint still starts from the beginning.
        Assert.Equal(0, httpContext.Request.Body.Position);
    }

    [Fact]
    public async Task InvokeAsync_WhenTheBodyCannotBeRead_LogsAPlaceholderAndStillCallsTheEndpoint()
    {
        CaptureSink sink = new CaptureSink();
        Logger logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
        EnrichRequestMiddleware middleware = new EnrichRequestMiddleware(context =>
        {
            logger.Information("Endpoint reached");

            return Task.CompletedTask;
        });
        DefaultHttpContext httpContext = new DefaultHttpContext();
        byte[] payload = Encoding.UTF8.GetBytes("{\"name\":\"pepe\"}");
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.ContentLength = payload.Length;
        httpContext.Request.Body = new UnreadableStream(payload);

        await middleware.InvokeAsync(httpContext);

        LogEvent logEvent = Assert.Single(sink.Events);
        Assert.Equal("[Error reading body]", ((ScalarValue)logEvent.Properties["RequestBody"]).Value);
        Assert.Equal(0, httpContext.Request.Body.Position);
    }

    private sealed class CaptureSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new List<LogEvent>();

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
