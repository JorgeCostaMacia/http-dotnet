# JorgeCostaMacia.Http.Serilog

**Serilog request-logging middleware** for ASP.NET Core — request body buffering, request- and authentication-level log-context enrichment, and Serilog's per-request summary log event with a status-based log level.

[![NuGet](https://img.shields.io/nuget/v/JorgeCostaMacia.Http.Serilog.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Http.Serilog/)
[![Downloads](https://img.shields.io/nuget/dt/JorgeCostaMacia.Http.Serilog.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Http.Serilog/)
[![Build](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/JorgeCostaMacia/http-dotnet.svg)](https://github.com/JorgeCostaMacia/http-dotnet/blob/main/LICENSE.txt)

---

## Install

```bash
dotnet add package JorgeCostaMacia.Http.Serilog
```

## Usage

Register in pipeline order:

```csharp
using JorgeCostaMacia.Http.Serilog.Infrastructure;

app.UseBodyBufferMiddleware();          // enable body re-reading
app.UseEnrichRequestMiddleware();       // scheme, host, ip, body, user-agent, X-Request-ID
app.UseSerilogRequestLogging(options => options.WithDefaults());   // one "RequestEnd" event per request
app.UseExceptionHandler(/* ... */);
// ... the rest of the pipeline
app.UseAuthentication();
app.UseEnrichAuthenticationMiddleware(); // UserName (after auth)
app.UseAuthorization();
```

The request log goes outside the exception handler and authentication. Serilog's request logging writes an exception that reaches it as a 500 at **Error**. Outside the exception handler, it sees the status that the handler wrote, so a not-found exception that the client gets as a 404 is logged as a 404. `WithDefaults` adds `UserName` to the `RequestEnd` event itself, so the event carries the user even though authentication runs after the request log. The exception handler runs inside the request enrichment too, so the log of an exception carries the `X-Request-ID`, the body and the other request properties.

A property that a middleware after the request log pushes to the `LogContext` reaches the logs written inside it, but not `RequestEnd`: its scope has closed when that event is written. To have it on `RequestEnd` too, also set it on Serilog's `IDiagnosticContext`, as `WithDefaults` does for `UserName`:

```csharp
app.Use(async (context, next) =>
{
    string tenant = context.Request.Headers["X-Tenant"].ToString();
    context.RequestServices.GetRequiredService<IDiagnosticContext>().Set("Tenant", tenant);   // RequestEnd

    using (LogContext.PushProperty("Tenant", tenant))                                         // the logs inside
    {
        await next(context);
    }
});
```

The request-completion event is logged at **Error** for exceptions / 5xx, **Warning** for 4xx, and **Information** otherwise.

The enrichment logs the request body of POST, PUT and PATCH requests that carry a `Content-Length`, so the payload is queryable in your log store. A request without it, such as a chunked one, logs an empty `RequestBody`:

- Only a text body is read: JSON (`application/json` and `+json`), XML (`application/xml` and `+xml`), `text/*` and `application/x-www-form-urlencoded`. Any other body, such as an upload, is never read: the log writes its media type and size, `[multipart/form-data, 52431 bytes]`.
- A text body is logged up to 1 MB. A longer one is cut there and ends with `…[truncated, N bytes]`, where N is its whole size.
- In a JSON body, a form body and the query string, the values of the fields that carry a secret are logged as `***`. A field carries a secret when its name, in any case and without `-` or `_`, contains `password`, `passwd`, `pwd`, `secret`, `token`, `apikey`, `authorization` or `credential`: `{"user":"ana","password":"***"}`, `?page=2&access_token=***`. A value that is an object or an array is hidden whole. An XML or plain-text body is logged as it is.
- Headers are not logged, except `User-Agent` and `X-Request-ID`, so `Authorization` and `Cookie` never reach the sink.

Bound the request size upstream (for example nginx `client_max_body_size`): the endpoint still reads the whole body.

## Requirements

A project on **.NET 10** or **.NET 11**.

Depends on [Serilog.AspNetCore](https://www.nuget.org/packages/Serilog.AspNetCore/) and the ASP.NET Core shared framework.

## About

`JorgeCostaMacia.Http.Serilog` is part of **[http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet)** — extensions for ASP.NET Core, each scoped to a single concern and reusable across your services. An independent project, not affiliated with Microsoft or the ASP.NET Core project.

- **Repository:** [github.com/JorgeCostaMacia/http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet)
- **Issues & requests:** [open an issue](https://github.com/JorgeCostaMacia/http-dotnet/issues)
- **Contributing:** [CONTRIBUTING.md](https://github.com/JorgeCostaMacia/http-dotnet/blob/main/CONTRIBUTING.md)
- **Security:** [report a vulnerability](https://github.com/JorgeCostaMacia/http-dotnet/security/advisories/new)

**Author:** Jorge Costa Maciá

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
