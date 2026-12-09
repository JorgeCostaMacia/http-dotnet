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

    private static async Task<LogEvent> Logged(
        string? contentType,
        byte[] payload,
        string queryString = ""
    )
    {
        CaptureSink sink = new CaptureSink();
        Logger logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
        EnrichRequestMiddleware middleware = new EnrichRequestMiddleware(context =>
        {
            logger.Information("Endpoint reached");

            return Task.CompletedTask;
        });
        DefaultHttpContext httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.ContentType = contentType;
        httpContext.Request.ContentLength = payload.Length;
        httpContext.Request.Body = new MemoryStream(payload);
        httpContext.Request.QueryString = new QueryString(queryString);

        await middleware.InvokeAsync(httpContext);

        Assert.Equal(0, httpContext.Request.Body.Position);

        return Assert.Single(sink.Events);
    }

    private static string Property(LogEvent logEvent, string name)
        => (string)((ScalarValue)logEvent.Properties[name]).Value!;

    [Theory]
    [InlineData("application/json")]
    [InlineData("application/json; charset=utf-8")]
    [InlineData("application/problem+json")]
    public async Task InvokeAsync_WithAJsonBody_HidesTheSecretValues(string contentType)
    {
        LogEvent logEvent = await Logged(
            contentType,
            Encoding.UTF8.GetBytes("{\"user\":\"ana\",\"password\":\"hunter2\"}"));

        Assert.Equal("{\"user\":\"ana\",\"password\":\"***\"}", Property(logEvent, "RequestBody"));
    }

    [Fact]
    public async Task InvokeAsync_WithAFormBody_HidesTheSecretValues()
    {
        LogEvent logEvent = await Logged(
            "application/x-www-form-urlencoded",
            Encoding.UTF8.GetBytes("grant_type=client_credentials&client_secret=s3cr3t"));

        Assert.Equal("grant_type=client_credentials&client_secret=***", Property(logEvent, "RequestBody"));
    }

    [Fact]
    public async Task InvokeAsync_WithASecretInTheQueryString_HidesItsValue()
    {
        LogEvent logEvent = await Logged(
            "application/json",
            Encoding.UTF8.GetBytes("{}"),
            "?page=2&access_token=abc");

        Assert.Equal("?page=2&access_token=***", Property(logEvent, "RequestQueryString"));
    }

    [Theory]
    [InlineData("application/xml", "<a><password>x</password></a>")]
    [InlineData("application/soap+xml", "<a/>")]
    [InlineData("text/plain; charset=utf-8", "plain text")]
    public async Task InvokeAsync_WithAnXmlOrTextBody_LogsItAsItIs(string contentType, string body)
    {
        LogEvent logEvent = await Logged(contentType, Encoding.UTF8.GetBytes(body));

        Assert.Equal(body, Property(logEvent, "RequestBody"));
    }

    [Theory]
    [InlineData("multipart/form-data; boundary=x", "[multipart/form-data, 10 bytes]")]
    [InlineData("application/octet-stream", "[application/octet-stream, 10 bytes]")]
    [InlineData("image/png", "[image/png, 10 bytes]")]
    [InlineData(null, "[no content type, 10 bytes]")]
    public async Task InvokeAsync_WithABodyThatIsNotText_LogsItsTypeAndSizeWithoutReadingIt(
        string? contentType,
        string expected
    )
    {
        LogEvent logEvent = await Logged(contentType, new byte[10]);

        Assert.Equal(expected, Property(logEvent, "RequestBody"));
    }

    [Fact]
    public async Task InvokeAsync_WithATextBodyOverTheLimit_CutsItAndSaysItsWholeSize()
    {
        int size = EnrichRequestMiddleware.MaxBodyBytes + 10;
        byte[] payload = Encoding.UTF8.GetBytes(new string('a', size));

        LogEvent logEvent = await Logged("text/plain", payload);

        Assert.Equal(
            new string('a', EnrichRequestMiddleware.MaxBodyBytes) + $"…[truncated, {size} bytes]",
            Property(logEvent, "RequestBody"));
    }

    [Fact]
    public async Task InvokeAsync_WithATextBodyAtTheLimit_LogsItWhole()
    {
        byte[] payload = Encoding.UTF8.GetBytes(new string('a', EnrichRequestMiddleware.MaxBodyBytes));

        LogEvent logEvent = await Logged("text/plain", payload);

        Assert.Equal(new string('a', EnrichRequestMiddleware.MaxBodyBytes), Property(logEvent, "RequestBody"));
    }

    private static async Task<LogEvent> Logged(HttpContext httpContext)
    {
        CaptureSink sink = new CaptureSink();
        Logger logger = new LoggerConfiguration().Enrich.FromLogContext().WriteTo.Sink(sink).CreateLogger();
        EnrichRequestMiddleware middleware = new EnrichRequestMiddleware(context =>
        {
            logger.Information("Endpoint reached");

            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(httpContext);

        return Assert.Single(sink.Events);
    }

    [Fact]
    public async Task InvokeAsync_WithTheRequestValues_PushesThemOntoTheLogContext()
    {
        DefaultHttpContext httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("api.example.com");
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.Headers.UserAgent = "curl/8.0";
        httpContext.Request.Headers["X-Request-ID"] = "req-1";
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("10.0.0.7");

        LogEvent logEvent = await Logged(httpContext);

        Assert.Equal("https", Property(logEvent, "RequestScheme"));
        Assert.Equal("api.example.com", Property(logEvent, "RequestHost"));
        Assert.Equal("10.0.0.7", Property(logEvent, "RequestIp"));
        Assert.Equal("application/json", Property(logEvent, "RequestContentType"));
        Assert.Equal("curl/8.0", Property(logEvent, "UserAgent"));
        Assert.Equal("req-1", Property(logEvent, "XRequestId"));
    }

    [Fact]
    public async Task InvokeAsync_WithoutTheOptionalValues_PushesUnknownOrEmpty()
    {
        LogEvent logEvent = await Logged(new DefaultHttpContext());

        Assert.Equal("unknown", Property(logEvent, "RequestIp"));
        Assert.Equal(string.Empty, Property(logEvent, "RequestContentType"));
        Assert.Equal("unknown", Property(logEvent, "UserAgent"));
        Assert.Equal("unknown", Property(logEvent, "XRequestId"));
        Assert.Equal(string.Empty, Property(logEvent, "RequestBody"));
    }

    [Fact]
    public async Task InvokeAsync_WithABodyOnAGet_DoesNotReadIt()
    {
        byte[] payload = Encoding.UTF8.GetBytes("{\"name\":\"pepe\"}");
        DefaultHttpContext httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Get;
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.ContentLength = payload.Length;
        httpContext.Request.Body = new MemoryStream(payload);

        LogEvent logEvent = await Logged(httpContext);

        Assert.Equal(string.Empty, Property(logEvent, "RequestBody"));
    }

    [Fact]
    public async Task InvokeAsync_WithABodyThatCannotSeek_DoesNotReadIt()
    {
        DefaultHttpContext httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.ContentType = "application/json";
        httpContext.Request.ContentLength = 10;
        httpContext.Request.Body = new NonSeekableStream();

        LogEvent logEvent = await Logged(httpContext);

        Assert.Equal(string.Empty, Property(logEvent, "RequestBody"));
    }

    private sealed class CaptureSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new List<LogEvent>();

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
