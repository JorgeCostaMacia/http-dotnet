using System.Text.Json;
using JorgeCostaMacia.Http.Domain;

namespace JorgeCostaMacia.Http.Tests.Domain;

public sealed class RequestHttpTests
{
    private sealed record TestRequest : RequestHttp
    {
        public TestRequest(
            Guid? id,
            Guid? correlation,
            DateTime? occurredAt
        ) : base(id, correlation, occurredAt)
        { }
    }

    [Fact]
    public void Ctor_WithNullValues_GeneratesIdCorrelationAndUtcTimestamp()
    {
        DateTime before = DateTime.UtcNow;
        TestRequest request = new TestRequest(
            null,
            null,
            null);

        Assert.NotEqual(Guid.Empty, request.AggregateId);
        Assert.Equal(request.AggregateId, request.AggregateCorrelationId);
        Assert.True(request.AggregateOccurredAt >= before);
        Assert.True(request.AggregateOccurredAt <= DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, request.AggregateOccurredAt.Kind);
    }

    [Fact]
    public void Ctor_WithAnIdButNoCorrelation_DefaultsTheCorrelationToTheId()
    {
        Guid id = Guid.NewGuid();

        TestRequest request = new TestRequest(
            id,
            null,
            null);

        Assert.Equal(id, request.AggregateCorrelationId);
    }

    [Fact]
    public void Ctor_WithEveryValueSupplied_KeepsTheSuppliedValues()
    {
        Guid id = Guid.NewGuid();
        Guid correlation = Guid.NewGuid();
        DateTime occurredAt = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        TestRequest request = new TestRequest(
            id,
            correlation,
            occurredAt);

        Assert.Equal(id, request.AggregateId);
        Assert.Equal(correlation, request.AggregateCorrelationId);
        Assert.Equal(occurredAt, request.AggregateOccurredAt);
    }

    // the usual request body: a positional record whose constructor takes no traceability values, so the
    // JSON sets them after the constructor ran.
    private sealed record CreateOrder(string Name) : RequestHttp(null, null, null);

    [Fact]
    public void Deserialize_WithOnlyAnAggregateId_DefaultsTheCorrelationToThatId()
    {
        Guid id = Guid.NewGuid();

        CreateOrder? request = JsonSerializer.Deserialize<CreateOrder>(
            $"{{\"name\":\"a\",\"aggregateId\":\"{id}\"}}",
            JsonSerializerOptions.Web);

        Assert.Equal(id, request?.AggregateId);
        Assert.Equal(id, request?.AggregateCorrelationId);
    }

    [Fact]
    public void Deserialize_WithAnIdAndACorrelation_KeepsBoth()
    {
        Guid id = Guid.NewGuid();
        Guid correlation = Guid.NewGuid();

        CreateOrder? request = JsonSerializer.Deserialize<CreateOrder>(
            $"{{\"aggregateCorrelationId\":\"{correlation}\",\"name\":\"a\",\"aggregateId\":\"{id}\"}}",
            JsonSerializerOptions.Web);

        Assert.Equal(id, request?.AggregateId);
        Assert.Equal(correlation, request?.AggregateCorrelationId);
    }

    [Fact]
    public void Equals_WithADefaultedAndAnExplicitCorrelationOfTheSameId_IsTrue()
    {
        Guid id = Guid.NewGuid();
        DateTime occurredAt = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        TestRequest defaulted = new TestRequest(
            id,
            null,
            occurredAt);
        TestRequest supplied = new TestRequest(
            id,
            id,
            occurredAt);

        Assert.Equal(defaulted, supplied);
        Assert.Equal(defaulted.GetHashCode(), supplied.GetHashCode());
    }
}
