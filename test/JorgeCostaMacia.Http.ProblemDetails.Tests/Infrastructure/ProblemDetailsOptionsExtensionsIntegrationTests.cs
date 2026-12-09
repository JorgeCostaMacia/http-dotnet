using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using JorgeCostaMacia.DDD.Exception.Domain;
using JorgeCostaMacia.Http.ProblemDetails.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JorgeCostaMacia.Http.ProblemDetails.Tests.Infrastructure;

// concrete subclasses: the family exceptions carry protected ctors (one per aggregate in real code).
file sealed class TestDomainException : DomainException
{
    public TestDomainException() : base(
        null,
        null,
        null,
        null,
        null,
        "boom",
        null
    )
    { }
}

// a compound property name ("FirstName") is the discriminator: only a real ConvertName pass turns its
// key into "first_name" and rewrites the quoted name inside the message.
file sealed class TestValidationException : ValidationException
{
    public TestValidationException() : base(
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        new List<ValidationFailure> { new ValidationFailure("FirstName", "'FirstName' is invalid") }
    )
    { }
}

file sealed record Payload(int Value);

file sealed record Person
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }
}

file sealed record Order
{
    public required OrderAddress Address { get; init; }

    public required List<OrderLine> Lines { get; init; }
}

file sealed record OrderAddress
{
    public required int ZipCode { get; init; }
}

file sealed record OrderLine
{
    public required int Quantity { get; init; }
}

/// <summary>
/// End-to-end tests over <see cref="ProblemDetailsOptionsExtensions.WithDefaults"/> through the real
/// ASP.NET Core exception pipeline (<c>UseExceptionHandler</c> → <c>IProblemDetailsService</c> → the
/// configured <see cref="JsonSerializerOptions"/>). This is the only place the emitted RFC 7807 body is
/// provable: the unit tests call the handlers directly and never exercise the middleware, the
/// <c>RequestId</c>/<c>TraceId</c>/<c>NodeId</c> enrichment, or JSON-key casing under a live policy.
/// The HTTP status itself is the exception-handler's contract, asserted in Http.Exception.Tests — here
/// every unhandled exception surfaces as the pipeline default, so only the body is under test.
/// </summary>
public sealed class ProblemDetailsOptionsExtensionsIntegrationTests
{
    private static async Task<(WebApplication App, HttpClient Client)> App()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        // mirror the real host's response-serialization config: a non-default naming policy the package
        // must honor on every JSON key. (The app also sets deserialization options — case-insensitivity,
        // trailing commas, required-ctor params — which don't affect the error response written here.)
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
        });
        builder.Services.AddProblemDetails(options => options.WithDefaults());
        // minimal-API binding failures return a bare 400 unless this is set — only then do they throw a
        // BadHttpRequestException that reaches the pipeline and gets a ProblemDetails body.
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

        WebApplication app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/domain", void () => throw new TestDomainException());
        app.MapGet("/domain-validation", void () => throw new TestValidationException());
        app.MapGet(
            "/fluent-validation",
            void () => throw new FluentValidation.ValidationException(
                new List<ValidationFailure> { new ValidationFailure("FirstName", "'FirstName' is invalid") }));
        app.MapGet("/boom", void () => throw new InvalidOperationException("crash"));
        app.MapPost("/typed", (Payload payload) => Results.Ok(payload));
        app.MapPost("/person", (Person person) => Results.Ok(person));
        app.MapPost("/order", (Order order) => Results.Ok(order));
        app.MapGet(
            "/validation-problem",
            () => Results.ValidationProblem(
                new Dictionary<string, string[]> { { "name", new string[] { "required" } } }));
        app.MapGet(
            "/problem-with-instance",
            () => Results.Problem(detail: "d", instance: "/orders/42", statusCode: 409));

        await app.StartAsync(TestContext.Current.CancellationToken);

        return (app, app.GetTestClient());
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        string json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        return JsonDocument.Parse(json).RootElement;
    }

    [Fact]
    public async Task WithDefaults_WithADomainException_RespondsWithApplicationProblemJson()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync("/domain", TestContext.Current.CancellationToken);

            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task WithDefaults_WithADomainException_WritesConvertedKeysAndTheShortTypeName()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync("/domain", TestContext.Current.CancellationToken);

            JsonElement body = await Body(response);
            // keys travel through the configured policy...
            Assert.True(body.TryGetProperty("aggregate_id", out JsonElement _));
            Assert.True(body.TryGetProperty("aggregate_code", out JsonElement _));
            // ...but the type is a data VALUE: its short name, which the policy does not convert.
            Assert.Equal("DomainException", body.GetProperty("aggregate_type").GetString());
            Assert.Equal("GET /domain", body.GetProperty("instance").GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithADomainException_CarriesRequestIdTraceIdAndNodeId()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync("/domain", TestContext.Current.CancellationToken);

            JsonElement body = await Body(response);
            Assert.True(body.TryGetProperty("request_id", out JsonElement _));
            Assert.True(body.TryGetProperty("trace_id", out JsonElement _));
            Assert.False(string.IsNullOrEmpty(body.GetProperty("node_id").GetString()));
        }
    }

    [Fact]
    public async Task WithDefaults_WithADomainValidationException_GroupsErrorsByConvertedFieldName()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync(
                "/domain-validation",
                TestContext.Current.CancellationToken);

            JsonElement errors = (await Body(response)).GetProperty("errors");
            Assert.Equal("'first_name' is invalid", errors.GetProperty("first_name")[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithARawFluentValidationException_GroupsErrorsByConvertedFieldName()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync(
                "/fluent-validation",
                TestContext.Current.CancellationToken);

            JsonElement errors = (await Body(response)).GetProperty("errors");
            Assert.Equal("'first_name' is invalid", errors.GetProperty("first_name")[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithAnUnexpectedException_NullsAggregateMetadataAndErrors()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync("/boom", TestContext.Current.CancellationToken);

            JsonElement body = await Body(response);
            Assert.Equal(JsonValueKind.Null, body.GetProperty("aggregate_id").ValueKind);
            Assert.Equal(JsonValueKind.Null, body.GetProperty("errors").ValueKind);
        }
    }

    [Fact]
    public async Task WithDefaults_WithAValidationProblemResult_KeepsItsErrorsUnderOneKey()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync(
                "/validation-problem",
                TestContext.Current.CancellationToken);

            // JsonDocument keeps the last of two equal keys, so the raw text is what shows a duplicate.
            string json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.Single(Regex.Matches(json, "\"errors\":"));
            JsonElement errors = JsonDocument.Parse(json).RootElement.GetProperty("errors");
            Assert.Equal("required", errors.GetProperty("name")[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithAnInstanceSetByTheEndpoint_KeepsIt()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.GetAsync(
                "/problem-with-instance",
                TestContext.Current.CancellationToken);

            Assert.Equal("/orders/42", (await Body(response)).GetProperty("instance").GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithAnInvalidFieldTypeInTheBody_GroupsTheErrorByConvertedFieldName()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.PostAsync(
                "/typed",
                new StringContent("{\"value\":\"x\"}", Encoding.UTF8, "application/json"),
                TestContext.Current.CancellationToken);

            JsonElement errors = (await Body(response)).GetProperty("errors");
            Assert.Equal("'value' has an invalid data type format.", errors.GetProperty("value")[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithAnInvalidValueInANestedField_KeysTheErrorByItsFullPath()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.PostAsync(
                "/order",
                new StringContent("{\"address\":{\"zip_code\":\"x\"},\"lines\":[]}", Encoding.UTF8, "application/json"),
                TestContext.Current.CancellationToken);

            JsonProperty error = Assert.Single((await Body(response)).GetProperty("errors").EnumerateObject());
            Assert.Equal("address.zip_code", error.Name);
            Assert.Equal("'address.zip_code' has an invalid data type format.", error.Value[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithARequiredPropertyMissingInACollectionItem_KeysTheErrorByItsFullPath()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.PostAsync(
                "/order",
                new StringContent(
                    "{\"address\":{\"zip_code\":1},\"lines\":[{\"quantity\":1},{}]}",
                    Encoding.UTF8,
                    "application/json"),
                TestContext.Current.CancellationToken);

            JsonProperty error = Assert.Single((await Body(response)).GetProperty("errors").EnumerateObject());
            Assert.Equal("lines[1].quantity", error.Name);
            Assert.Equal("'lines[1].quantity' must be present.", error.Value[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithMissingRequiredProperties_GroupsAnErrorUnderEachConvertedFieldName()
    {
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.PostAsync(
                "/person",
                new StringContent("{}", Encoding.UTF8, "application/json"),
                TestContext.Current.CancellationToken);

            JsonElement errors = (await Body(response)).GetProperty("errors");
            Assert.Equal("'first_name' must be present.", errors.GetProperty("first_name")[0].GetString());
            Assert.Equal("'last_name' must be present.", errors.GetProperty("last_name")[0].GetString());
        }
    }

    [Fact]
    public async Task WithDefaults_WithAnEmptyBody_ReportsTheMissingBody()
    {
        // .NET 10's empty-body wording ("Implicit body inferred ... but no body was provided.") differs
        // from older runtimes' ("Required parameter ... was not provided from body."); the handler must
        // match both so an empty body reports the missing-body error instead of degrading to null.
        (WebApplication app, HttpClient client) = await App();
        await using (app)
        {
            HttpResponseMessage response = await client.PostAsync(
                "/typed",
                new StringContent("", Encoding.UTF8, "application/json"),
                TestContext.Current.CancellationToken);

            JsonElement errors = (await Body(response)).GetProperty("errors");
            Assert.Equal("A non-empty request body is required.", errors.GetProperty("request")[0].GetString());
        }
    }
}
