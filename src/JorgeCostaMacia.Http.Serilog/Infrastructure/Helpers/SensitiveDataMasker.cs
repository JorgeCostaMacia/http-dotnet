using System.Text;
using System.Text.Json;

namespace JorgeCostaMacia.Http.Serilog.Infrastructure.Helpers;

/// <summary>
/// Hides the values of the fields that carry a secret in the text that the request log writes: a JSON body,
/// a form body and a query string. A field carries a secret when its name, in any case and without
/// <c>-</c> or <c>_</c>, contains one of <see cref="_sensitiveFragments"/>, so <c>password</c>,
/// <c>clientSecret</c>, <c>access_token</c> and <c>X-Api-Key</c> are all hidden. The value becomes
/// <see cref="Mask"/>; the name and the rest of the text stay as they are.
/// </summary>
internal static class SensitiveDataMasker
{
    /// <summary>The text that takes the place of a hidden value.</summary>
    internal const string Mask = "***";

    /// <summary>The fragments of a field name that mark its value as a secret, in lower case.</summary>
    private static readonly string[] _sensitiveFragments = new string[]
    {
        "password",
        "passwd",
        "pwd",
        "secret",
        "token",
        "apikey",
        "authorization",
        "credential"
    };

    /// <summary>
    /// Tells whether a field name marks its value as a secret.
    /// </summary>
    /// <param name="name">The field name.</param>
    /// <returns><see langword="true"/> when the value must be hidden.</returns>
    internal static bool IsSensitive(string name)
    {
        string normalized = name.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal);

        foreach (string fragment in _sensitiveFragments)
        {
            if (normalized.Contains(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Hides the values of the secret fields of a query string or a form body: <c>a=1&amp;token=x</c> gives
    /// <c>a=1&amp;token=***</c>. A leading <c>?</c> stays.
    /// </summary>
    /// <param name="text">The query string or the form body.</param>
    /// <returns>The text with the secret values hidden.</returns>
    internal static string MaskForm(string text)
    {
        if (text.Length == 0)
        {
            return text;
        }

        bool question = text[0] == '?';
        string[] pairs = (question ? text[1..] : text).Split('&');

        for (int i = 0; i < pairs.Length; i++)
        {
            int equals = pairs[i].IndexOf('=', StringComparison.Ordinal);

            if (equals > 0 && IsSensitive(Decode(pairs[i][..equals])))
            {
                pairs[i] = pairs[i][..(equals + 1)] + Mask;
            }
        }

        return (question ? "?" : string.Empty) + string.Join('&', pairs);
    }

    /// <summary>
    /// Hides the values of the secret fields of a JSON text, at any depth: <c>{"user":"ana","password":"x"}</c>
    /// gives <c>{"user":"ana","password":"***"}</c>. A value that is an object or an array is hidden whole. The
    /// text does not need to be valid JSON: a body cut at the size limit is read up to where it ends.
    /// </summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The text with the secret values hidden.</returns>
    internal static string MaskJson(string json)
    {
        StringBuilder output = new StringBuilder(json.Length);
        int position = 0;

        while (position < json.Length)
        {
            char current = json[position];

            if (current != '"')
            {
                output.Append(current);
                position++;

                continue;
            }

            int end = StringEnd(json, position);
            string token = json[position..end];
            output.Append(token);
            position = end;

            int colon = SkipWhitespace(json, position);

            if (colon >= json.Length || json[colon] != ':' || !IsSensitive(Name(token)))
            {
                continue;
            }

            int value = SkipWhitespace(json, colon + 1);
            output.Append(json, position, value - position);

            if (value >= json.Length)
            {
                position = value;

                continue;
            }

            output.Append('"').Append(Mask).Append('"');
            position = ValueEnd(json, value);
        }

        return output.ToString();
    }

    /// <summary>
    /// Gives the index just after the string that starts at <paramref name="start"/>, or the end of the text
    /// when the string is not closed.
    /// </summary>
    private static int StringEnd(string json, int start)
    {
        int position = start + 1;

        while (position < json.Length)
        {
            if (json[position] == '\\')
            {
                position += 2;

                continue;
            }

            if (json[position] == '"')
            {
                return position + 1;
            }

            position++;
        }

        return json.Length;
    }

    /// <summary>
    /// Gives the index just after the value that starts at <paramref name="start"/>: a string, an object or
    /// an array with all it holds, or a number, <c>true</c>, <c>false</c> or <c>null</c>.
    /// </summary>
    private static int ValueEnd(string json, int start)
    {
        char first = json[start];

        if (first == '"')
        {
            return StringEnd(json, start);
        }

        if (first == '{' || first == '[')
        {
            int depth = 0;
            int position = start;

            while (position < json.Length)
            {
                char current = json[position];

                if (current == '"')
                {
                    position = StringEnd(json, position);

                    continue;
                }

                if (current == '{' || current == '[')
                {
                    depth++;
                }
                else if (current == '}' || current == ']')
                {
                    depth--;

                    if (depth == 0)
                    {
                        return position + 1;
                    }
                }

                position++;
            }

            return json.Length;
        }

        int end = start;

        while (end < json.Length && json[end] != ',' && json[end] != '}' && json[end] != ']'
            && !char.IsWhiteSpace(json[end]))
        {
            end++;
        }

        return end;
    }

    /// <summary>Gives the index of the first character at or after <paramref name="start"/> that is not white
    /// space.</summary>
    private static int SkipWhitespace(string json, int start)
    {
        int position = start;

        while (position < json.Length && char.IsWhiteSpace(json[position]))
        {
            position++;
        }

        return position;
    }

    /// <summary>
    /// Gives the field name that a JSON string token holds, with its escapes resolved, so <c>"password"</c>
    /// gives <c>password</c>, the name that the endpoint binds. A token that is not a valid JSON string gives
    /// its raw content.
    /// </summary>
    private static string Name(string token)
    {
        string raw = token.Length >= 2 && token[^1] == '"' ? token[1..^1] : token[1..];

        if (!raw.Contains('\\', StringComparison.Ordinal))
        {
            return raw;
        }

        try
        {
            return JsonSerializer.Deserialize<string>(token) ?? raw;
        }
        catch (JsonException)
        {
            return raw;
        }
    }

    /// <summary>Decodes a form or query name, where <c>+</c> is a space.</summary>
    private static string Decode(string name)
    {
        try
        {
            return Uri.UnescapeDataString(name.Replace('+', ' '));
        }
        catch (UriFormatException)
        {
            return name;
        }
    }
}
