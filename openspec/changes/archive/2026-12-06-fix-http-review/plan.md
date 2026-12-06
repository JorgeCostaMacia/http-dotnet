---
name: "fix-http-review"
description: "Specifies the breaking fixes of the 5.2.1 review: server cancellations and denied files as 500, the short aggregate type, validation errors by JSON path, the host's ProblemDetails customization kept, request bodies logged as text up to 1 MB with secrets hidden, and the middleware extensions on IApplicationBuilder."
created_at: "2026-12-06T16:00:00Z"
story: "none"

created_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"

implemented_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"
last_implementation_at: "2026-12-06T16:00:00Z"
---

# Fix the status codes, error bodies and request log found in the 5.2.1 review

## Goal

The 5.2.1 review found server faults answered as client faults (499 for a server timeout, 403 for a denied file), an `aggregateType` that breaks on nested and generic types, validation errors whose keys and messages do not match the JSON that the client sent, a `WithDefaults()` that drops the host's ProblemDetails customization, and a request log that reads any body whole and writes secrets in clear. This change fixes them and specifies the result. Several fixes change a status code, a response body or a log value that someone can depend on, so the release is a major.

## Decisions

- The fixes were implemented before this change was written, in one pull request on the branch `review-fixes-202612061600`, after the owner decided each point. This change specifies them after the fact, as the rule "Features start with a plan" of `AGENTS.md` asks of every breaking change, as ddd-dotnet did for its 11.2.4 review.
- `OperationCanceledException` maps to 500, not 499: a client abort never reaches the selector (ASP.NET Core sets 499 itself and calls no handler), so the selector only sees the server's own timeouts.
- `UnauthorizedAccessException` maps to 500, not 403: .NET throws it for file permissions; a forbidding business rule uses a `DomainException` with 403. The owner's services raise 401 and 403 through authentication handlers, not through this exception.
- A `DomainException` with code 500 stays at Warning "RequestFail" in `Http.Exception.Serilog`: a domain exception is a rule of the business, and "RequestEnd" already logs every 500 at Error.
- `aggregateType` follows the `Type.Name` rule of ddd-dotnet 12, so the response and the exception message name the type the same way.
- The validation messages replace the display name of FluentValidation (`'First Name'`) by the JSON path; the discarded alternative was to keep the display name, which no client field matches.
- The secret field names are a fixed list in the package, with no option: a service that needs another name can ask for an option later, as a feature.
- The body limit is 1 MB, fixed. Any other body is never read and is written as its media type and size.
- `JorgeCostaMacia.DDD.Exception` moves to 12.0.0, because a major of it is a major here too and this major ships now.
- Kept as they are, by the owner's choice: the forwarded-headers networks (the README already shows how to add a proxy), `nodeId` in every error response, and `instance` as `METHOD /path`.
- Out of scope: the repository files aligned with the other libraries (`PackageProjectUrl`, no explicit SourceLink package, the release concurrency comment, `.editorconfig`, `SECURITY.md`, `CONTRIBUTING.md`, the OpenSpec context and the READMEs' requirement line), which change no public behavior.

## Phases

### Phase 1: The review fixes, in one pull request

Every fix of the review, with its tests and the package READMEs that describe it. The fixes are delivered together because each one alone is a breaking change and they ship in the same major.

**Contracts**

```csharp
// JorgeCostaMacia.Http.Exception: status codes
public static int DefaultStatusCodeSelector(System.Exception exception);   // OperationCanceledException and UnauthorizedAccessException: 500

// JorgeCostaMacia.Http.ProblemDetails: options
public static ProblemDetailsOptions WithDefaults(this ProblemDetailsOptions options);   // keeps and runs the host's CustomizeProblemDetails after the defaults

// JorgeCostaMacia.Http.Serilog: pipeline
public static IApplicationBuilder UseBodyBufferMiddleware(this IApplicationBuilder app);            // was WebApplication
public static IApplicationBuilder UseEnrichRequestMiddleware(this IApplicationBuilder app);         // was WebApplication
public static IApplicationBuilder UseEnrichAuthenticationMiddleware(this IApplicationBuilder app);  // was WebApplication
```

```text
// ProblemDetails body
aggregateType: the short name of the type (OrderNotFoundException, NotFoundException`1)
errors: keyed by JSON path (address.streetName, lines[1].productName); each message names the path

// Request log properties
RequestBody: a text body up to 1 MB, "…[truncated, N bytes]" past it; "[<media type>, N bytes]" for any other body; secret values as ***
RequestQueryString: secret values as ***
```

**Tests**

- `ExceptionHandlerOptionsExtensionsTests`: a server cancellation, a `TaskCanceledException` and an `UnauthorizedAccessException` answer 500.
- `DomainExceptionHandlerTests`: the short type name for a namespaced, nested, generic and bare type.
- `ValidationErrorsHelperTests`: real FluentValidation messages, nested and indexed paths, a message that quotes the property name or no name, a rule on the whole model, the snake_case policy.
- `ProblemDetailsOptionsExtensionsTests`: the defaults alone, and the host's customization that runs after them.
- `SensitiveDataMaskerTests`: the secret names and the ordinary ones, JSON at any depth with strings, numbers, null, objects and arrays, a JSON text cut at the limit, a secret word inside a value, form bodies and query strings.
- `EnrichRequestMiddlewareTests`: JSON, form and query masking through the middleware, XML and text as they are, binary bodies as type and size, the 1 MB limit and the body at the limit.
- `SerilogMiddlewareTests`: the middleware inside a `UseWhen` branch.

- [x] Map `OperationCanceledException` and `UnauthorizedAccessException` to 500 in `DefaultStatusCodeSelector`, and update the Http.Exception README.
- [x] Write the short type name in `aggregateType`, by the rule of ddd-dotnet.
- [x] Key the validation errors by JSON path and name the path in each message.
- [x] Keep and run the host's `CustomizeProblemDetails` after the defaults, and update the Http.ProblemDetails README.
- [x] Read only a text body, up to 1 MB, write any other body as its type and size, and hide the secret values of JSON, form bodies and the query string; update the Http.Serilog README.
- [x] Make the three middleware extensions extend `IApplicationBuilder`.
- [x] Raise `JorgeCostaMacia.DDD.Exception` to 12.0.0.
- [x] Run the build, the format check and the tests, and fix what fails.

## Next step

Nothing: the change is implemented and archived.
