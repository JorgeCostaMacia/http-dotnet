# JorgeCostaMacia.Http.ProblemDetails

**RFC 7807 ProblemDetails, enriched** — consistent error responses for ASP.NET Core that add `requestId`, `traceId`, `nodeId` and domain aggregate metadata (`aggregateId` / `aggregateCode` / `aggregateType`), plus per-field `errors` for validation and bad-request failures, all following your JSON naming policy.

[![NuGet](https://img.shields.io/nuget/v/JorgeCostaMacia.Http.ProblemDetails.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Http.ProblemDetails/)
[![Downloads](https://img.shields.io/nuget/dt/JorgeCostaMacia.Http.ProblemDetails.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Http.ProblemDetails/)
[![Build](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/JorgeCostaMacia/http-dotnet.svg)](https://github.com/JorgeCostaMacia/http-dotnet/blob/main/LICENSE.txt)

---

## Install

```bash
dotnet add package JorgeCostaMacia.Http.ProblemDetails
```

## Usage

```csharp
using JorgeCostaMacia.Http.ProblemDetails.Infrastructure;

builder.Services.AddProblemDetails(options => options.WithDefaults());
```

Every error response gets `requestId`, `traceId` and `nodeId`, and an `instance` with the method and path of the request (`GET /orders/42`) when the endpoint set none. A `DomainException` contributes its aggregate metadata (and, for a `ValidationException`, a per-field `errors` dictionary); a `BadHttpRequestException` contributes `errors` describing missing/invalid JSON fields. All keys follow the app's configured `JsonNamingPolicy`.

`aggregateType` is the short name of the type, as `Type.Name` gives it: `Shop.Orders.OrderNotFoundException` gives `OrderNotFoundException`, a nested `Shop.Errors+OrderNotFound` gives `OrderNotFound`, and a generic type keeps its arity, ``NotFoundException`1``.

The keys of `errors` are the JSON paths of the properties, each segment converted by the naming policy and each index kept: `firstName`, `address.streetName`, `lines[1].productName`. A request body that cannot be bound uses the same paths: a text in the number `address.zip` gives `'address.zip' has an invalid data type format.`, and a required `qty` missing in the second line gives `'lines[1].qty' must be present.`. A dictionary key in brackets (`tags['a b']`) stays as the client sent it, and a body of the wrong type at the root keeps the `request` key. Each message names the same path in place of the display name that FluentValidation writes, so `'First Name' must not be empty.` becomes `'firstName' must not be empty.`, in the language of the request culture.

A `CustomizeProblemDetails` that the app sets before `WithDefaults` is kept and runs after the defaults, so it can add fields or change them:

```csharp
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions["tenant"] = "shop";
    options.WithDefaults();
});
```

To have Minimal-API model-binding failures (missing/invalid request body) reach this handler as a `BadHttpRequestException`, instead of a bare `400` with no body, enable it on the app:

```csharp
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
```

The `ProblemDetails` record (implementing `IResponseHttp`) is also provided as the canonical response shape for documentation and typed clients.

## Requirements

A project on **.NET 10** or **.NET 11**.

Depends on [JorgeCostaMacia.Http](https://www.nuget.org/packages/JorgeCostaMacia.Http/), [JorgeCostaMacia.DDD.Exception](https://www.nuget.org/packages/JorgeCostaMacia.DDD.Exception/), [FluentValidation](https://www.nuget.org/packages/FluentValidation/) and the ASP.NET Core shared framework.

## About

`JorgeCostaMacia.Http.ProblemDetails` is part of **[http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet)** — extensions for ASP.NET Core, each scoped to a single concern and reusable across your services. An independent project, not affiliated with Microsoft or the ASP.NET Core project.

- **Repository:** [github.com/JorgeCostaMacia/http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet)
- **Issues & requests:** [open an issue](https://github.com/JorgeCostaMacia/http-dotnet/issues)
- **Contributing:** [CONTRIBUTING.md](https://github.com/JorgeCostaMacia/http-dotnet/blob/main/CONTRIBUTING.md)
- **Security:** [report a vulnerability](https://github.com/JorgeCostaMacia/http-dotnet/security/advisories/new)

**Author:** Jorge Costa Maciá

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
