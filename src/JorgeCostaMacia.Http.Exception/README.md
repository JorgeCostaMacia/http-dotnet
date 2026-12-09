# JorgeCostaMacia.Http.Exception

**Status-code policy for ASP.NET Core's exception handler** — an `ExceptionHandlerOptions` extension that maps known exception types to the right HTTP status code, applied from the host's `UseExceptionHandler`, so unhandled exceptions produce consistent responses.

[![NuGet](https://img.shields.io/nuget/v/JorgeCostaMacia.Http.Exception.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Http.Exception/)
[![Downloads](https://img.shields.io/nuget/dt/JorgeCostaMacia.Http.Exception.svg)](https://www.nuget.org/packages/JorgeCostaMacia.Http.Exception/)
[![Build](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml)
[![License](https://img.shields.io/github/license/JorgeCostaMacia/http-dotnet.svg)](https://github.com/JorgeCostaMacia/http-dotnet/blob/main/LICENSE.txt)

---

## Install

```bash
dotnet add package JorgeCostaMacia.Http.Exception
```

## Usage

```csharp
using JorgeCostaMacia.Http.Exception.Infrastructure;
using JorgeCostaMacia.Http.ProblemDetails.Infrastructure;

builder.Services.AddProblemDetails(options => options.WithDefaults());   // or plain AddProblemDetails() — REQUIRED:
                                                                        // without an IProblemDetailsService the pipeline
                                                                        // throws InvalidOperationException at startup

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions().WithDefaultStatusCodes());
```

Pair it with [`JorgeCostaMacia.Http.ProblemDetails`](https://www.nuget.org/packages/JorgeCostaMacia.Http.ProblemDetails/) (`AddProblemDetails(o => o.WithDefaults())`) so the mapped status codes ship with the enriched RFC 7807 body.

`DefaultStatusCodeSelector` is public, so you can compose it — map a third-party exception explicitly and delegate the rest to the default.

## Status code mapping

| Exception | HTTP status |
| --- | --- |
| `DomainException` (and derived) | its own `AggregateHttpCode` |
| `BadHttpRequestException` | its own `StatusCode` |
| `FluentValidation.ValidationException` | 400 |
| `NotImplementedException` | 501 |
| anything else | 500 |

Programming-error exceptions (`ArgumentException`, `InvalidOperationException`…) and upstream-dependency failures fall through to 500 on purpose, so a bug never masquerades as a client error and the response never leaks — via a gateway code — that a downstream exists.

`OperationCanceledException` and `TaskCanceledException` are a 500 too. When the client aborts, ASP.NET Core sets 499 itself and never calls the selector, so the only cancellation that reaches it is the server's own, a timeout. `UnauthorizedAccessException` is a 500 as well: .NET throws it for a denied file or folder, a fault of the server. Authorization answers 401 and 403 without an exception, and a business rule that forbids throws a `DomainException` with 403.

## Requirements

A project on **.NET 10** or **.NET 11**.

Depends on [JorgeCostaMacia.DDD.Exception](https://www.nuget.org/packages/JorgeCostaMacia.DDD.Exception/), [FluentValidation](https://www.nuget.org/packages/FluentValidation/) and the ASP.NET Core shared framework.

## About

`JorgeCostaMacia.Http.Exception` is part of **[http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet)** — extensions for ASP.NET Core, each scoped to a single concern and reusable across your services. An independent project, not affiliated with Microsoft or the ASP.NET Core project.

- **Repository:** [github.com/JorgeCostaMacia/http-dotnet](https://github.com/JorgeCostaMacia/http-dotnet)
- **Issues & requests:** [open an issue](https://github.com/JorgeCostaMacia/http-dotnet/issues)
- **Contributing:** [CONTRIBUTING.md](https://github.com/JorgeCostaMacia/http-dotnet/blob/main/CONTRIBUTING.md)
- **Security:** [report a vulnerability](https://github.com/JorgeCostaMacia/http-dotnet/security/advisories/new)

**Author:** Jorge Costa Maciá

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
