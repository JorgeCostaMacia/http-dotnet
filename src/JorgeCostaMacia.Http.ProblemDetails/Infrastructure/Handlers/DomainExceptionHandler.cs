using System.Text.Json;
using JorgeCostaMacia.DDD.Exception.Domain;
using JorgeCostaMacia.Http.ProblemDetails.Infrastructure.Helpers;

namespace JorgeCostaMacia.Http.ProblemDetails.Infrastructure.Handlers;

/// <summary>
/// Enriches the <see cref="Microsoft.AspNetCore.Http.ProblemDetailsContext"/> for a
/// <see cref="DomainException"/> with aggregate metadata and, for validation failures, a
/// per-field error dictionary.
/// </summary>
internal static class DomainExceptionHandler
{
    /// <summary>
    /// Adds <c>AggregateId</c>, <c>AggregateCode</c>, and <c>AggregateType</c> extensions to the
    /// <see cref="Microsoft.AspNetCore.Http.ProblemDetailsContext.ProblemDetails"/>, converting
    /// every key (and, for a <see cref="ValidationException"/>, the property names referenced in
    /// each error message) through <paramref name="namingPolicy"/>, so error responses keep the
    /// same casing as the rest of the API's JSON.
    /// <para>
    /// For a <see cref="ValidationException"/>, also adds an <c>Errors</c> extension grouping
    /// <see cref="FluentValidation.Results.ValidationFailure"/> messages by property name. For
    /// any other <see cref="DomainException"/>, <c>Errors</c> is set to <see langword="null"/>,
    /// keeping the field present for consistent client-side handling.
    /// </para>
    /// </summary>
    /// <param name="ctx">The <see cref="Microsoft.AspNetCore.Http.ProblemDetailsContext"/> being customized.</param>
    /// <param name="exception">The <see cref="DomainException"/> being handled.</param>
    /// <param name="namingPolicy">The naming policy used to convert extension keys and field names.</param>
    public static void Handle(
        Microsoft.AspNetCore.Http.ProblemDetailsContext ctx,
        DomainException exception,
        JsonNamingPolicy namingPolicy
    )
    {
        ctx.ProblemDetails.Extensions[namingPolicy.ConvertName("AggregateId")] = exception.AggregateId;
        ctx.ProblemDetails.Extensions[namingPolicy.ConvertName("AggregateCode")] = exception.AggregateCode;
        // the naming policy converts JSON KEYS; the type name is a data VALUE, so the policy leaves it as it is.
        // The response carries the short name (OrderNotFoundException), while the log of
        // Http.Exception.Serilog carries the full name (Shop.Orders.OrderNotFoundException).
        ctx.ProblemDetails.Extensions[namingPolicy.ConvertName("AggregateType")] =
            TypeName(exception.AggregateType);

        if (exception is ValidationException ex)
        {
            ctx.ProblemDetails.Extensions[namingPolicy.ConvertName("Errors")] =
                ValidationErrorsHelper.Build(ex.Validations, namingPolicy);
        }
        else
        {
            ctx.ProblemDetails.Extensions[namingPolicy.ConvertName("Errors")] = null;
        }
    }

    /// <summary>
    /// The short name of a type from its full name, by the rule of the <c>Type.Name</c> of ddd-dotnet: the
    /// generic arguments (from the first <c>[</c>) go, then the namespace and any declaring type (up to the
    /// last <c>.</c> or <c>+</c>). <c>Shop.Orders.Order</c> gives <c>Order</c>, <c>Shop.Outer+Nested</c>
    /// gives <c>Nested</c>, and <c>Shop.Box`1[[System.Int32, …]]</c> gives <c>Box`1</c>.
    /// </summary>
    /// <param name="aggregateType">The full name of the type.</param>
    /// <returns>The short name of the type.</returns>
    private static string TypeName(string aggregateType)
    {
        int generic = aggregateType.IndexOf('[', StringComparison.Ordinal);
        string name = generic < 0 ? aggregateType : aggregateType[..generic];

        return name[(name.LastIndexOfAny(new char[] { '.', '+' }) + 1)..];
    }
}
