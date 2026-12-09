# Changelog

Every released version, newest first. Each entry starts with what a consumer of these packages has to do, when there is something, then lists every change that reaches them. Changes to the docs, CI, tests or build alone are not listed. Up to 5.1.1, an entry listed only what to act on, and versions with nothing to act on were not listed.

## [9.0.0](https://github.com/JorgeCostaMacia/http-dotnet/compare/v8.0.0...v9.0.0) (2026-12-09)


### ⚠ BREAKING CHANGES

* **deps:** the packages that map the domain exceptions (JorgeCostaMacia.Http.Exception, JorgeCostaMacia.Http.Exception.Serilog and JorgeCostaMacia.Http.ProblemDetails) now need JorgeCostaMacia.DDD.Exception 13.0.2 or later. Its API is the same as in 12.x. If your project references JorgeCostaMacia.DDD.Exception 12.x directly, raise it to 13.0.2, or the restore fails with NU1605 (package downgrade). The other JorgeCostaMacia.DDD.* packages can stay on 12.x, but 13.x changes the range of the date and UUID value objects: read the ddd-dotnet 13.0.0 notes before you raise them.

### Fixed

* **deps:** require JorgeCostaMacia.DDD.Exception 13.0.2, and bump Serilog and Microsoft.* ([#23](https://github.com/JorgeCostaMacia/http-dotnet/issues/23)) ([b0f5fce](https://github.com/JorgeCostaMacia/http-dotnet/commit/b0f5fced9839c4ab612f31e48cfc530c389f1cd2))

## [8.0.0](https://github.com/JorgeCostaMacia/http-dotnet/compare/v7.0.1...v8.0.0) (2026-12-09)


### ⚠ BREAKING CHANGES

* key the errors of a request body that cannot be bound by the full JSON path

### Added

* key the errors of a request body that cannot be bound by the full JSON path ([ee8457f](https://github.com/JorgeCostaMacia/http-dotnet/commit/ee8457f675aa82b3256255cdc89ae1e183be6a53))

## [7.0.1](https://github.com/JorgeCostaMacia/http-dotnet/compare/v7.0.0...v7.0.1) (2026-12-09)


### Fixed

* a JSON request body that sets aggregateId and no aggregateCorrelationId has that id as its correlation id ([d44bd3b](https://github.com/JorgeCostaMacia/http-dotnet/commit/d44bd3b4a7be368114ba85900c41f421a42186d4))
* close the gaps that the full review found in error bodies, request logging and OpenAPI ([d44bd3b](https://github.com/JorgeCostaMacia/http-dotnet/commit/d44bd3b4a7be368114ba85900c41f421a42186d4))
* register UseSerilogRequestLogging before UseExceptionHandler and authentication, as the Http.Serilog README now says, so the RequestEnd event has the status code that the client gets ([d44bd3b](https://github.com/JorgeCostaMacia/http-dotnet/commit/d44bd3b4a7be368114ba85900c41f421a42186d4))
* to log each exception once, set the Serilog override for Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware that the Http.Exception.Serilog README gives ([d44bd3b](https://github.com/JorgeCostaMacia/http-dotnet/commit/d44bd3b4a7be368114ba85900c41f421a42186d4))
* with a naming policy other than camelCase, the OpenAPI document names the enrichment fields as the response does, so generate its clients again ([d44bd3b](https://github.com/JorgeCostaMacia/http-dotnet/commit/d44bd3b4a7be368114ba85900c41f421a42186d4))

## [7.0.0](https://github.com/JorgeCostaMacia/http-dotnet/compare/v6.0.0...v7.0.0) (2026-12-08)


### ⚠ BREAKING CHANGES

* the exception handler no longer logs `RequestCrash`. An unexpected exception is `RequestFail` at level Error. A query, a dashboard or an alert on `RequestCrash` must filter on `RequestFail` and the level Error. While some services still run 6.x, one filter covers both: `RequestCrash`, or `RequestFail` at Error.

### Added

* log every exception of the exception handler as RequestFail, with the level as the outcome ([a6e1702](https://github.com/JorgeCostaMacia/http-dotnet/commit/a6e17029da141a99fae81029e6ab032069fc1396))

## [6.0.0](https://github.com/JorgeCostaMacia/http-dotnet/compare/v5.2.1...v6.0.0) (2026-12-06)


### ⚠ BREAKING CHANGES

* a server-side `OperationCanceledException` and an `UnauthorizedAccessException` answer 500 instead of 499 and 403; `aggregateType`, the keys of `errors` and their messages change for nested, indexed, generic and display-named cases; `RequestBody` and `RequestQueryString` write secret values as `***`, and `RequestBody` holds `[<type>, N bytes]` for a body that is not text and stops at 1 MB; the `Use…Middleware` extensions take `IApplicationBuilder`; `JorgeCostaMacia.DDD.Exception` 12 is required. Check alerts on 499 or 403, clients that read `aggregateType` or `errors`, and Loki queries on `RequestBody`.

### Fixed

* status codes, error bodies and request log found in the 5.2.1 review ([#10](https://github.com/JorgeCostaMacia/http-dotnet/issues/10)) ([8f464ac](https://github.com/JorgeCostaMacia/http-dotnet/commit/8f464ac3a4130a759f4ca7b65838d543964d07e5))

## [5.2.1](https://github.com/JorgeCostaMacia/http-dotnet/compare/v5.2.0...v5.2.1) (2026-12-03)


### Fixed

* **deps:** reference the packages of each target's own .NET ([#6](https://github.com/JorgeCostaMacia/http-dotnet/issues/6)) ([0d07c07](https://github.com/JorgeCostaMacia/http-dotnet/commit/0d07c0758dc45cea0a85124eb64abba5c9a8035b))

## [5.2.0](https://github.com/JorgeCostaMacia/http-dotnet/compare/v5.1.1...v5.2.0) (2026-12-03)


### Added

* target .NET 11 as well as .NET 10, with JorgeCostaMacia.DDD.Exception 11.1.0 ([51cc182](https://github.com/JorgeCostaMacia/http-dotnet/commit/51cc18299f29cfaa18d018ec85fb387f661fe870))

## 5.1.0

The log messages are PascalCase event names: `Request End` is `RequestEnd`, `Request Fail` is `RequestFail` and `Request Crash` is `RequestCrash`. A query, a dashboard or an alert on the old text needs the new one.

## 5.0.0

The `JorgeCostaMacia.Http.*` packages continue here from http-net with the same ids, in a major because the exceptions the handlers map now come from `JorgeCostaMacia.DDD.Exception` 11.0.0 (ddd-dotnet): bump them together with it and rename `JorgeCostaMacia.Exception` to `JorgeCostaMacia.DDD.Exception` in your `using`s. Nothing else changes.
