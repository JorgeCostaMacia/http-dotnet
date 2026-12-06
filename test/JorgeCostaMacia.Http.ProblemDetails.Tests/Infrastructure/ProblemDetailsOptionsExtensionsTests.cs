using JorgeCostaMacia.Http.ProblemDetails.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace JorgeCostaMacia.Http.ProblemDetails.Tests.Infrastructure;

public sealed class ProblemDetailsOptionsExtensionsTests
{
    private static Microsoft.AspNetCore.Http.ProblemDetailsContext Context()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddOptions();
        DefaultHttpContext httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        return new Microsoft.AspNetCore.Http.ProblemDetailsContext { HttpContext = httpContext };
    }

    [Fact]
    public void WithDefaults_WithNoCustomizationOfTheHost_AddsTheDefaults()
    {
        ProblemDetailsOptions options = new ProblemDetailsOptions().WithDefaults();
        Microsoft.AspNetCore.Http.ProblemDetailsContext context = Context();

        options.CustomizeProblemDetails!(context);

        Assert.Equal(Environment.MachineName, context.ProblemDetails.Extensions["nodeId"]);
    }

    [Fact]
    public void WithDefaults_WithACustomizationOfTheHost_RunsItAfterTheDefaults()
    {
        List<string> calls = new List<string>();
        ProblemDetailsOptions options = new ProblemDetailsOptions
        {
            CustomizeProblemDetails = context =>
            {
                calls.Add(context.ProblemDetails.Extensions.ContainsKey("nodeId") ? "host after defaults" : "host");
                context.ProblemDetails.Extensions["nodeId"] = "replica-1";
                context.ProblemDetails.Extensions["tenant"] = "shop";
            }
        };
        options.WithDefaults();
        Microsoft.AspNetCore.Http.ProblemDetailsContext context = Context();

        options.CustomizeProblemDetails!(context);

        Assert.Equal("host after defaults", Assert.Single(calls));
        Assert.Equal("replica-1", context.ProblemDetails.Extensions["nodeId"]);
        Assert.Equal("shop", context.ProblemDetails.Extensions["tenant"]);
        Assert.True(context.ProblemDetails.Extensions.ContainsKey("requestId"));
    }
}
