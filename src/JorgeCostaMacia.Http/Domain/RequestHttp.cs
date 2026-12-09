namespace JorgeCostaMacia.Http.Domain;

/// <summary>
/// Provides a base implementation for all HTTP Request messages within the domain.
/// Centralizes mandatory tracing, correlation, and auditing metadata required for distributed systems.
/// </summary>
/// <remarks>
/// <para>
/// This abstract record ensures that every incoming HTTP request is enriched with
/// traceability identifiers, fulfilling the requirements for correlation and causality
/// tracking across microservices and asynchronous workflows.
/// </para>
///
/// <para>Properties include:</para>
/// <list type="bullet">
///    <item><description><see cref="AggregateId"/>: Unique identifier for the specific request instance, used for
///    idempotency.</description></item>
///    <item><description><see cref="AggregateCorrelationId"/>: Links related messages within a single distributed
///    transaction or workflow.</description></item>
///    <item><description><see cref="AggregateOccurredAt"/>: UTC timestamp of when the request was
///    generated.</description></item>
/// </list>
///
/// <para>
/// As an <c>abstract record</c>, it guarantees immutability and value-based equality.
/// This base type intentionally exposes only a <c>protected</c> constructor: it is not
/// meant to be invoked directly, but rather forwarded to by the public constructor of
/// each concrete derived record via <c>: base(...)</c>. This centralizes traceability
/// metadata initialization while letting derived types control their own public
/// construction surface (and, by extension, how they integrate with serialization
/// frameworks such as <c>System.Text.Json</c>).
/// </para>
///
/// <para>
/// Note: the <c>Aggregate</c> prefix follows this package's internal naming convention,
/// consistent with the rest of the DDD-based ecosystem. It serves three purposes: linking
/// the same identifier across HTTP requests, domain events, and aggregates (e.g. the
/// <see cref="AggregateId"/> used here is the same one later used to raise or operate on
/// the corresponding domain event/aggregate); avoiding name collisions with properties
/// declared by derived types; and signaling, by convention, that a member relates to the
/// aggregate rather than being request-specific.
/// </para>
/// </remarks>
public abstract record RequestHttp : IRequestHttp
{
    // null while the correlation follows the id: a JSON body that sets only "aggregateId" sets it after the
    // constructor ran, and the correlation must follow that id, not the one the constructor generated.
    private readonly Guid? _aggregateCorrelationId;

    /// <summary>
    /// Unique identifier for this specific request instance.
    /// Crucial for idempotent processing and tracking the request's lifecycle in logs.
    /// </summary>
    public Guid AggregateId { get; init; }

    /// <summary>
    /// Identifier used to correlate this request with other related operations,
    /// commands, or events in a distributed workflow context. When none is supplied, it is
    /// <see cref="AggregateId"/>, also when the id is set after construction (by a JSON body or a
    /// <c>with</c> expression).
    /// </summary>
    public Guid AggregateCorrelationId
    {
        get => _aggregateCorrelationId ?? AggregateId;
        init => _aggregateCorrelationId = value;
    }

    /// <summary>
    /// UTC timestamp representing exactly when this request was issued.
    /// Used for causality tracking, ordering, and auditing purposes.
    /// </summary>
    public DateTime AggregateOccurredAt { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestHttp"/> record with
    /// nullable traceability metadata, generating automatic defaults whenever
    /// a specific value is not supplied.
    /// </summary>
    /// <param name="aggregateId">
    /// The unique request identifier. If <c>null</c>, a new <see cref="Guid"/> will be generated
    /// as a time-ordered UUIDv7 (<see cref="Guid.CreateVersion7()"/>).
    /// </param>
    /// <param name="aggregateCorrelationId">
    /// The correlation identifier. If <c>null</c>, it defaults to the value of <paramref name="aggregateId"/>.
    /// </param>
    /// <param name="aggregateOccurredAt">
    /// The UTC timestamp when the request was issued. If <c>null</c>, it defaults to <see cref="DateTime.UtcNow"/>.
    /// </param>
    protected RequestHttp(
        Guid? aggregateId,
        Guid? aggregateCorrelationId,
        DateTime? aggregateOccurredAt
    )
    {
        AggregateId = aggregateId ?? Guid.CreateVersion7();
        _aggregateCorrelationId = aggregateCorrelationId;
        AggregateOccurredAt = aggregateOccurredAt ?? DateTime.UtcNow;
    }

    /// <summary>
    /// Compares the values that the properties expose, so a correlation that follows the id equals the
    /// same correlation supplied explicitly.
    /// </summary>
    /// <param name="other">The request to compare with.</param>
    /// <returns><see langword="true"/> when both are the same type and carry the same values.</returns>
    public virtual bool Equals(RequestHttp? other) =>
        ReferenceEquals(this, other)
        || (other is not null
            && EqualityContract == other.EqualityContract
            && AggregateId == other.AggregateId
            && AggregateCorrelationId == other.AggregateCorrelationId
            && AggregateOccurredAt == other.AggregateOccurredAt);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        HashCode.Combine(
            EqualityContract,
            AggregateId,
            AggregateCorrelationId,
            AggregateOccurredAt);
}
