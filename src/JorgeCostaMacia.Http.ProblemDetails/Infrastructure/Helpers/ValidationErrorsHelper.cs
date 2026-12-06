using System.Text.Json;
using FluentValidation.Results;

namespace JorgeCostaMacia.Http.ProblemDetails.Infrastructure.Helpers;

/// <summary>
/// Builds the ProblemDetails <c>Errors</c> extension from a set of <see cref="ValidationFailure"/>,
/// grouping messages by the JSON path of the property and naming that path inside each message — so
/// validation responses keep the same casing as the rest of the API's JSON.
/// </summary>
internal static class ValidationErrorsHelper
{
    /// <summary>
    /// Groups <paramref name="failures"/> by the JSON path of the property into a field → messages dictionary.
    /// The path converts each segment through <paramref name="namingPolicy"/> and keeps the indexes:
    /// <c>Address.StreetName</c> gives <c>address.streetName</c> and <c>Items[0].Name</c> gives
    /// <c>items[0].name</c>. Two names that collide under the policy (<c>Id</c> and <c>ID</c> give <c>id</c>)
    /// merge into one entry instead of throwing a duplicate-key exception.
    /// <para>
    /// FluentValidation quotes the display name of the property in its messages (<c>'First Name'</c>), so each
    /// message gets the JSON path in its place (<c>'firstName'</c>), and a message that quotes the property
    /// name itself (<c>'FirstName'</c>) gets it too. A message that quotes neither stays as it is.
    /// </para>
    /// </summary>
    /// <param name="failures">The validation failures to render.</param>
    /// <param name="namingPolicy">The naming policy used to convert field names.</param>
    /// <returns>A dictionary mapping the JSON path of each property to its error messages.</returns>
    public static Dictionary<string, string[]> Build(
        IEnumerable<ValidationFailure> failures,
        JsonNamingPolicy namingPolicy
    )
        => failures
            .Select(failure => (Path: Path(failure.PropertyName, namingPolicy), Failure: failure))
            .GroupBy(item => item.Path)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => Message(item.Failure, item.Path)).ToArray());

    /// <summary>
    /// Converts each segment of a property path through <paramref name="namingPolicy"/>, keeping the dots
    /// and the indexes as they are.
    /// </summary>
    /// <param name="propertyName">The property path of FluentValidation, such as <c>Items[0].Name</c>.</param>
    /// <param name="namingPolicy">The naming policy used to convert each segment.</param>
    /// <returns>The JSON path of the property.</returns>
    private static string Path(string? propertyName, JsonNamingPolicy namingPolicy)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return string.Empty;
        }

        string[] segments = propertyName.Split('.');

        for (int i = 0; i < segments.Length; i++)
        {
            int index = segments[i].IndexOf('[', StringComparison.Ordinal);
            string name = index < 0 ? segments[i] : segments[i][..index];
            string indexes = index < 0 ? string.Empty : segments[i][index..];

            segments[i] = (name.Length == 0 ? name : namingPolicy.ConvertName(name)) + indexes;
        }

        return string.Join('.', segments);
    }

    /// <summary>
    /// Puts the JSON path in place of the quoted display name and the quoted property name of the message.
    /// </summary>
    /// <param name="failure">The validation failure.</param>
    /// <param name="path">The JSON path of the property.</param>
    /// <returns>The message that names the JSON path.</returns>
    private static string Message(ValidationFailure failure, string path)
    {
        string message = failure.ErrorMessage ?? string.Empty;

        if (path.Length == 0)
        {
            return message;
        }

        if (failure.FormattedMessagePlaceholderValues is not null
            && failure.FormattedMessagePlaceholderValues.TryGetValue("PropertyName", out object? displayName)
            && displayName is string display
            && display.Length > 0)
        {
            message = message.Replace($"'{display}'", $"'{path}'", StringComparison.Ordinal);
        }

        if (!string.IsNullOrEmpty(failure.PropertyName))
        {
            message = message.Replace($"'{failure.PropertyName}'", $"'{path}'", StringComparison.Ordinal);
        }

        return message;
    }
}
