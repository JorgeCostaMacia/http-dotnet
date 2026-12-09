using System.Text.Json;
using JorgeCostaMacia.Http.OpenApi.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JorgeCostaMacia.Http.OpenApi.Tests.Infrastructure;

public sealed class ProblemDetailsSchemaTransformerTests
{
    /// <summary>Generates the OpenAPI document over a TestServer and returns its <c>components/schemas</c> node, with
    /// both a ProblemDetails and a ValidationProblemDetails response produced so both schemas appear.</summary>
    private static async Task<JsonElement> Schemas(JsonNamingPolicy? namingPolicy = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        if (namingPolicy is not null)
        {
            builder.Services.ConfigureHttpJsonOptions(options =>
                options.SerializerOptions.PropertyNamingPolicy = namingPolicy);
        }

        builder.Services.AddOpenApi(options => options.AddSchemaTransformer<ProblemDetailsSchemaTransformer>());

        await using WebApplication app = builder.Build();
        app.MapOpenApi();
        app.MapGet("/resource", () => "ok").ProducesProblem(StatusCodes.Status400BadRequest);
        app.MapPost("/resource", () => "ok").ProducesValidationProblem();

        await app.StartAsync(TestContext.Current.CancellationToken);

        string document = await app.GetTestClient().GetStringAsync(
            "/openapi/v1.json",
            TestContext.Current.CancellationToken);

        return JsonDocument.Parse(document).RootElement.GetProperty("components").GetProperty("schemas");
    }

    private static async Task<JsonElement> ProblemDetailsSchema()
        => (await Schemas()).GetProperty("ProblemDetails").GetProperty("properties");

    [Fact]
    public async Task TransformAsync_OnProblemDetails_DeclaresTheEnrichmentProperties()
    {
        JsonElement properties = await ProblemDetailsSchema();

        Assert.True(properties.TryGetProperty("errors", out _));
        Assert.True(properties.TryGetProperty("requestId", out _));
        Assert.True(properties.TryGetProperty("traceId", out _));
        Assert.True(properties.TryGetProperty("nodeId", out _));
        Assert.True(properties.TryGetProperty("aggregateId", out _));
        Assert.True(properties.TryGetProperty("aggregateCode", out _));
        Assert.True(properties.TryGetProperty("aggregateType", out _));
    }

    [Fact]
    public async Task TransformAsync_OnProblemDetails_TypesErrorsAsANullableDictionaryOfMessageArrays()
    {
        JsonElement errors = (await ProblemDetailsSchema()).GetProperty("errors");
        string raw = errors.GetRawText();

        Assert.Contains("object", raw);   // a generated client must type it as a real payload...
        Assert.Contains("null", raw);     // ...that may also be null for non-validation errors
        Assert.True(errors.TryGetProperty("additionalProperties", out JsonElement values));
        Assert.Contains("array", values.GetRawText());
    }

    [Fact]
    public async Task TransformAsync_OnHttpValidationProblemDetails_DeclaresTheTracingAndAggregateProperties()
    {
        JsonElement schemas = await Schemas();

        // .ProducesValidationProblem() surfaces HttpValidationProblemDetails; the transformer enriches
        // it (and the MVC ValidationProblemDetails) with the same tracing + aggregate fields as the base
        // ProblemDetails — but NOT the extra "errors" (validation types already carry their own).
        JsonElement properties = schemas.GetProperty("HttpValidationProblemDetails").GetProperty("properties");

        Assert.True(properties.TryGetProperty("requestId", out _));
        Assert.True(properties.TryGetProperty("traceId", out _));
        Assert.True(properties.TryGetProperty("nodeId", out _));
        Assert.True(properties.TryGetProperty("aggregateId", out _));
        Assert.True(properties.TryGetProperty("aggregateCode", out _));
        Assert.True(properties.TryGetProperty("aggregateType", out _));
    }

    [Fact]
    public async Task TransformAsync_WithASnakeCaseNamingPolicy_DeclaresTheKeysThatTheResponseCarries()
    {
        JsonElement properties = (await Schemas(JsonNamingPolicy.SnakeCaseLower))
            .GetProperty("ProblemDetails")
            .GetProperty("properties");

        Assert.True(properties.TryGetProperty("errors", out _));
        Assert.True(properties.TryGetProperty("request_id", out _));
        Assert.True(properties.TryGetProperty("trace_id", out _));
        Assert.True(properties.TryGetProperty("node_id", out _));
        Assert.True(properties.TryGetProperty("aggregate_id", out _));
        Assert.True(properties.TryGetProperty("aggregate_code", out _));
        Assert.True(properties.TryGetProperty("aggregate_type", out _));
        Assert.False(properties.TryGetProperty("requestId", out _));
    }
}
