using System.Text;
using JorgeCostaMacia.Http.Serilog.Infrastructure.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Serilog.Context;

namespace JorgeCostaMacia.Http.Serilog.Infrastructure.Middlewares;

/// <summary>
/// Middleware that enriches the Serilog <see cref="LogContext"/> with request-level diagnostic data for
/// the duration of the request: scheme, host, client IP, content type, query string, body, user agent,
/// and the <c>X-Request-ID</c> header.
/// </summary>
/// <remarks>
/// <para>
/// The request body is only read when the method is POST, PUT, or PATCH, a positive <c>ContentLength</c>
/// is present, and the stream is seekable (i.e. after <see cref="BodyBufferMiddleware"/> has run earlier
/// in the pipeline). Reading the body resets its position back to zero afterwards so downstream
/// middleware and the endpoint can still read it; if reading fails for any reason, the body is reported
/// as <c>"[Error reading body]"</c> instead of throwing.
/// </para>
/// <para>
/// Only a text body is read: JSON (<c>application/json</c> and <c>+json</c>), XML (<c>application/xml</c>
/// and <c>+xml</c>), <c>text/*</c> and <c>application/x-www-form-urlencoded</c>. Any other body, such as an
/// upload, is never read and is reported as its media type and size, <c>"[multipart/form-data, 52431
/// bytes]"</c>. A text body is read up to <see cref="MaxBodyBytes"/>; a longer one is cut there and ends with
/// <c>"…[truncated, N bytes]"</c>, where N is its whole size.
/// </para>
/// <para>
/// The values of the fields that carry a secret (<c>password</c>, <c>secret</c>, <c>token</c>, <c>apiKey</c>,
/// <c>authorization</c>, <c>credential</c>…, in any case) are written as <c>***</c> in a JSON body, a form
/// body and the query string. An XML or plain-text body is written as it is.
/// </para>
/// </remarks>
public sealed class EnrichRequestMiddleware
{
    /// <summary>The most bytes of a text body that the log writes: 1 MB.</summary>
    internal const int MaxBodyBytes = 1024 * 1024;

    private readonly RequestDelegate _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="EnrichRequestMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    public EnrichRequestMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Reads the request body (when applicable), pushes the request diagnostic properties onto the
    /// <see cref="LogContext"/>, then invokes the rest of the pipeline within that scope.
    /// </summary>
    /// <param name="context">The current <see cref="HttpContext"/>.</param>
    /// <returns>A task that completes when the rest of the pipeline has run.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        string body = string.Empty;

        if ((HttpMethods.IsPost(context.Request.Method)
                || HttpMethods.IsPut(context.Request.Method)
                || HttpMethods.IsPatch(context.Request.Method))
            && context.Request.ContentLength > 0
            && context.Request.Body.CanSeek)
        {
            body = await Body(context.Request, context.Request.ContentLength.Value);
        }

        using (LogContext.PushProperty("RequestScheme", context.Request.Scheme))
        using (LogContext.PushProperty("RequestHost", context.Request.Host.Value))
        using (LogContext.PushProperty("RequestIp", context.Connection.RemoteIpAddress?.ToString() ?? "unknown"))
        using (LogContext.PushProperty("RequestContentType", context.Request.ContentType ?? string.Empty))
        using (LogContext.PushProperty(
            "RequestQueryString",
            SensitiveDataMasker.MaskForm(context.Request.QueryString.Value ?? string.Empty)))
        using (LogContext.PushProperty("RequestBody", body))
        using (LogContext.PushProperty(
            "UserAgent",
            context.Request.Headers.TryGetValue("User-Agent", out StringValues userAgent)
                ? !string.IsNullOrEmpty(userAgent) ? userAgent.ToString() : "unknown"
                : "unknown"))
        using (LogContext.PushProperty(
            "XRequestId",
            context.Request.Headers.TryGetValue("X-Request-ID", out StringValues xRequestId)
                ? !string.IsNullOrEmpty(xRequestId) ? xRequestId.ToString() : "unknown"
                : "unknown"))
        {
            await _next(context);
        }
    }

    /// <summary>
    /// Gives the body as the log writes it: a text body read up to <see cref="MaxBodyBytes"/> with its secret
    /// values hidden, or the media type and the size of any other body.
    /// </summary>
    /// <param name="request">The request, with a seekable body.</param>
    /// <param name="length">The size of the body in bytes.</param>
    /// <returns>The body for the log.</returns>
    private static async Task<string> Body(HttpRequest request, long length)
    {
        MediaTypeHeaderValue? mediaType = MediaTypeHeaderValue.TryParse(
            request.ContentType,
            out MediaTypeHeaderValue? parsed)
            ? parsed
            : null;
        string type = mediaType?.MediaType.Value ?? "no content type";
        BodyKind kind = Kind(mediaType);

        if (kind == BodyKind.Binary)
        {
            return $"[{type}, {length} bytes]";
        }

        string text;

        try
        {
            request.Body.Position = 0;
            int size = (int)Math.Min(length, MaxBodyBytes);
            byte[] buffer = new byte[size];
            int read = await request.Body.ReadAtLeastAsync(buffer, size, throwOnEndOfStream: false);
            text = Encoding.UTF8.GetString(buffer, 0, read);
        }
        catch
        {
            return "[Error reading body]";
        }
        finally
        {
            // always rewind — a read that failed mid-stream must not leave the endpoint's
            // model binding starting from wherever the read stopped.
            request.Body.Position = 0;
        }

        text = kind switch
        {
            BodyKind.Json => SensitiveDataMasker.MaskJson(text),
            BodyKind.Form => SensitiveDataMasker.MaskForm(text),
            _ => text
        };

        return length > MaxBodyBytes ? $"{text}…[truncated, {length} bytes]" : text;
    }

    /// <summary>
    /// Gives the kind of a body from its media type.
    /// </summary>
    /// <param name="mediaType">The media type, or <see langword="null"/> when the request has none.</param>
    /// <returns>The kind of the body.</returns>
    private static BodyKind Kind(MediaTypeHeaderValue? mediaType)
    {
        if (mediaType is null)
        {
            return BodyKind.Binary;
        }

        StringSegment type = mediaType.Type;
        StringSegment subType = mediaType.SubTypeWithoutSuffix;
        StringSegment suffix = mediaType.Suffix;

        if (type.Equals("application", StringComparison.OrdinalIgnoreCase))
        {
            if (subType.Equals("json", StringComparison.OrdinalIgnoreCase)
                || suffix.Equals("json", StringComparison.OrdinalIgnoreCase))
            {
                return BodyKind.Json;
            }

            if (subType.Equals("x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
            {
                return BodyKind.Form;
            }

            if (subType.Equals("xml", StringComparison.OrdinalIgnoreCase)
                || suffix.Equals("xml", StringComparison.OrdinalIgnoreCase))
            {
                return BodyKind.Text;
            }

            return BodyKind.Binary;
        }

        return type.Equals("text", StringComparison.OrdinalIgnoreCase) ? BodyKind.Text : BodyKind.Binary;
    }

    /// <summary>How the log writes a body.</summary>
    private enum BodyKind
    {
        /// <summary>Not read: the log writes its media type and size.</summary>
        Binary,

        /// <summary>Read and written as it is.</summary>
        Text,

        /// <summary>Read, with the secret values of its JSON hidden.</summary>
        Json,

        /// <summary>Read, with the secret values of its form fields hidden.</summary>
        Form
    }
}
