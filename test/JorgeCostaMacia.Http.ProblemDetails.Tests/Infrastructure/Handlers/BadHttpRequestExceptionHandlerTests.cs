using System.Text.Json;
using JorgeCostaMacia.Http.ProblemDetails.Infrastructure.Handlers;
using Microsoft.AspNetCore.Http;

namespace JorgeCostaMacia.Http.ProblemDetails.Tests.Infrastructure.Handlers;

public sealed class BadHttpRequestExceptionHandlerTests
{
    private static Microsoft.AspNetCore.Http.ProblemDetailsContext Context()
        => new Microsoft.AspNetCore.Http.ProblemDetailsContext() { HttpContext = new DefaultHttpContext() };

    [Fact]
    public void Handle_WithAnUnrecognizedWording_NullsTheAggregateExtensions()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();

        BadHttpRequestExceptionHandler.Handle(ctx, new BadHttpRequestException("whatever"), JsonNamingPolicy.CamelCase);

        Assert.Null(ctx.ProblemDetails.Extensions["aggregateId"]);
        Assert.Null(ctx.ProblemDetails.Extensions["aggregateCode"]);
        Assert.Null(ctx.ProblemDetails.Extensions["aggregateType"]);
    }

    [Fact]
    public void Handle_WithAnUnrecognizedWording_KeepsErrorsPresentAndNull()
    {
        // a runtime rewording (or another version's message) must not silently drop the field
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException("some future wording"),
            JsonNamingPolicy.CamelCase);

        Assert.True(ctx.ProblemDetails.Extensions.ContainsKey("errors"));
        Assert.Null(ctx.ProblemDetails.Extensions["errors"]);
    }

    [Fact]
    public void Handle_WithTheMissingBodyWording_MapsToARequestError()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException("Required parameter \"TestRequest request\" was not provided from body."),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal("A non-empty request body is required.", Assert.Single(errors["request"]));
    }

    [Fact]
    public void Handle_WithTheNet10MissingBodyWording_MapsToARequestError()
    {
        // .NET 10 reworded the empty-body case to "Implicit body inferred ... but no body was provided."
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException("Implicit body inferred for parameter \"request\" but no body was provided. Did you mean to use a Service instead?"),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal("A non-empty request body is required.", Assert.Single(errors["request"]));
    }

    [Fact]
    public void Handle_WithTheUnreadableJsonWording_MapsToARequestError()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException(
                "Failed to read parameter \"TestRequest request\" from the request body as JSON."),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal("One or more fields have an invalid data type format.", Assert.Single(errors["request"]));
    }

    // The two JsonException paths: a body that misses required members, and a field of the wrong type. Real
    // requests reach both; ProblemDetailsOptionsExtensionsIntegrationTests sends them through the pipeline.
    [Fact]
    public void Handle_WithMissingRequiredProperties_MapsEachFieldToItsOwnError()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();
        // The runtime's own wording, verified against System.Text.Json on net10: the type is quoted too.
        JsonException inner = new JsonException("JSON deserialization for type 'Sample' was missing required properties including: 'firstName'; 'lastName'.");

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException(
                "bad",
                inner),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal(2, errors.Count);
        Assert.Equal("'firstName' must be present.", Assert.Single(errors["firstName"]));
        Assert.Equal("'lastName' must be present.", Assert.Single(errors["lastName"]));
    }

    // The field names are quoted in the message; when none can be pulled out, the report falls back to
    // one generic entry rather than an empty errors object.
    [Fact]
    public void Handle_WithMissingRequiredPropertiesButNoExtractableField_FallsBackToOneRequestError()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();
        JsonException inner = new JsonException("JSON deserialization for type 'Sample' was missing required properties including: 'request'; 'nested.field'.");

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException(
                "bad",
                inner),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal("One or more required fields are not present.", Assert.Single(errors["request"]));
    }

    [Fact]
    public void Handle_WithAnInvalidPropertyType_NamesTheFieldFromTheJsonPath()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();
        // A real path from the runtime: $.age for a field that failed to convert.
        JsonException inner = new JsonException(
            "The JSON value could not be converted to System.Int32.",
            "$.age",
            0,
            56);

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException(
                "bad",
                inner),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal("'age' has an invalid data type format.", Assert.Single(errors["age"]));
    }

    // A path with nothing after the root ("$.") names no field, so the report stays generic.
    [Fact]
    public void Handle_WithAnInvalidPropertyTypeAndNoFieldInThePath_FallsBackToOneRequestError()
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();
        JsonException inner = new JsonException(
            "The JSON value could not be converted.",
            "$.",
            0,
            0);

        BadHttpRequestExceptionHandler.Handle(
            ctx,
            new BadHttpRequestException(
                "bad",
                inner),
            JsonNamingPolicy.CamelCase);

        Dictionary<string, string[]> errors =
            Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
        Assert.Equal("One or more fields have an invalid data type format.", Assert.Single(errors["request"]));
    }

    // The paths below are the ones that System.Text.Json reports on net10 for each kind of failure.
    [Fact]
    public void Handle_WithAnInvalidValueInANestedField_KeysTheErrorByItsFullPath()
    {
        Dictionary<string, string[]> errors = Errors(Invalid("$.address.zip"));

        Assert.Equal("'address.zip' has an invalid data type format.", Assert.Single(Assert.Single(errors).Value));
        Assert.Equal("address.zip", Assert.Single(errors).Key);
    }

    [Fact]
    public void Handle_WithAnInvalidValueInACollectionItem_KeepsTheIndex()
    {
        Dictionary<string, string[]> errors = Errors(Invalid("$.lines[1].qty"));

        Assert.Equal("lines[1].qty", Assert.Single(errors).Key);
    }

    [Fact]
    public void Handle_WithAPathSentInAnotherCase_ConvertsEachName()
    {
        Dictionary<string, string[]> errors = Errors(Invalid("$.Address.Zip"));

        Assert.Equal("address.zip", Assert.Single(errors).Key);
    }

    [Fact]
    public void Handle_WithANameInBrackets_KeepsItAsSent()
    {
        Dictionary<string, string[]> errors = Errors(Invalid("$.tags['a b']"));

        Assert.Equal("tags['a b']", Assert.Single(errors).Key);
    }

    [Fact]
    public void Handle_WithAnInvalidValueAtTheRoot_FallsBackToOneRequestError()
    {
        Dictionary<string, string[]> errors = Errors(Invalid("$"));

        Assert.Equal("One or more fields have an invalid data type format.", Assert.Single(errors["request"]));
    }

    [Fact]
    public void Handle_WithMissingRequiredPropertiesInANestedObject_PrefixesThePathOfTheObject()
    {
        Dictionary<string, string[]> errors = Errors(Missing("Address", "zip", "$.address"));

        Assert.Equal("'address.zip' must be present.", Assert.Single(errors["address.zip"]));
    }

    [Fact]
    public void Handle_WithMissingRequiredPropertiesInACollectionItem_PrefixesThePathOfTheItem()
    {
        Dictionary<string, string[]> errors = Errors(Missing("Line", "qty", "$.lines[1]"));

        Assert.Equal("'lines[1].qty' must be present.", Assert.Single(errors["lines[1].qty"]));
    }

    private static JsonException Invalid(string path)
        => new JsonException("The JSON value could not be converted to System.Int32.", path, 0, 0);

    private static JsonException Missing(
        string type,
        string field,
        string path
    ) => new JsonException(
        $"JSON deserialization for type '{type}' was missing required properties including: '{field}'.",
        path,
        0,
        0);

    private static Dictionary<string, string[]> Errors(JsonException inner)
    {
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx = Context();

        BadHttpRequestExceptionHandler.Handle(ctx, new BadHttpRequestException("bad", inner), JsonNamingPolicy.CamelCase);

        return Assert.IsType<Dictionary<string, string[]>>(ctx.ProblemDetails.Extensions["errors"]);
    }
}
