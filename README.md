<p align="center">
  <img src="https://raw.githubusercontent.com/JorgeCostaMacia/http-dotnet/main/assets/social-preview.png" width="100%" alt="http-dotnet" />
</p>

# http-dotnet

> Extensions for [ASP.NET Core](https://learn.microsoft.com/aspnet/core/) — request/response base contracts, RFC 7807 ProblemDetails with domain metadata, the exception handler, Serilog request logging, API versioning, OpenAPI and forwarded-headers defaults — each scoped to a single concern and shipped independently under `JorgeCostaMacia.Http.*`.

[![License](https://img.shields.io/github/license/JorgeCostaMacia/http-dotnet.svg)](LICENSE.txt)
[![Release](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml/badge.svg?branch=main)](https://github.com/JorgeCostaMacia/http-dotnet/actions/workflows/release.yml)

Part of the `JorgeCostaMacia.*` family, alongside [ddd-dotnet](https://github.com/JorgeCostaMacia/ddd-dotnet) (whose exception hierarchy these handlers map to HTTP), [bus-dotnet](https://github.com/JorgeCostaMacia/bus-dotnet) (messaging), [quartz-dotnet](https://github.com/JorgeCostaMacia/quartz-dotnet) (Quartz.NET extensions) and [serilog-dotnet](https://github.com/JorgeCostaMacia/serilog-dotnet) (the Serilog baseline).

An independent project: it builds on ASP.NET Core through its own extension points (extensions on the options and builders the host already writes, middleware and exception handlers) and is not affiliated with Microsoft or the ASP.NET Core project.

## Requirements

A project on **.NET 10** or **.NET 11**.

## Packages

| Package | What it does |
| --- | --- |
| [JorgeCostaMacia.Http](https://www.nuget.org/packages/JorgeCostaMacia.Http/) | HTTP request/response base contracts — traceable abstract records. |
| [JorgeCostaMacia.Http.Exception](https://www.nuget.org/packages/JorgeCostaMacia.Http.Exception/) | The status-code policy for the exception handler: maps domain / validation / bad-request exceptions to HTTP status codes. |
| [JorgeCostaMacia.Http.Exception.Serilog](https://www.nuget.org/packages/JorgeCostaMacia.Http.Exception.Serilog/) | Serilog logging of unhandled exceptions, enriched with aggregate metadata. |
| [JorgeCostaMacia.Http.ForwardedHeaders](https://www.nuget.org/packages/JorgeCostaMacia.Http.ForwardedHeaders/) | Forwarded-headers defaults for a service behind a proxy on the same host or Docker's bridge. |
| [JorgeCostaMacia.Http.MinimalApi.Versioning](https://www.nuget.org/packages/JorgeCostaMacia.Http.MinimalApi.Versioning/) | URL-segment API versioning for Minimal APIs. |
| [JorgeCostaMacia.Http.OpenApi](https://www.nuget.org/packages/JorgeCostaMacia.Http.OpenApi/) | A schema transformer for the native OpenAPI generation that adds the enriched RFC 7807 fields to the ProblemDetails schemas. |
| [JorgeCostaMacia.Http.ProblemDetails](https://www.nuget.org/packages/JorgeCostaMacia.Http.ProblemDetails/) | Enriched RFC 7807 ProblemDetails responses with domain metadata and per-field errors. |
| [JorgeCostaMacia.Http.Serilog](https://www.nuget.org/packages/JorgeCostaMacia.Http.Serilog/) | Serilog request-logging middleware: body buffering, enrichment and a per-request summary. |

## Upgrading

What each version asks of you, when it asks anything, and what it changes are in [CHANGELOG.md](CHANGELOG.md). Every run on `main` that makes no release also publishes a prerelease, `X.Y.Z-dev.<run>`, to try a change before its release; depend only on the stable versions. The runs go one at a time: after quick merges, only the last one publishes, and its prerelease has the changes of the ones before.

## Contact

- [LinkedIn](https://www.linkedin.com/in/jorge-costa-macia-842817164/)
- [GitHub](https://github.com/JorgeCostaMacia/)
- [Bitbucket](https://bitbucket.org/jorgecostamacia/)
