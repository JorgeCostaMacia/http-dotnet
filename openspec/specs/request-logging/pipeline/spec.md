# request-logging/pipeline Specification

## Purpose

Lets an application add the request-logging middleware to any part of its pipeline, a branch included, not only to the top level of the application.

## Requirements

### Requirement: The middleware extensions take any application builder

`UseBodyBufferMiddleware`, `UseEnrichRequestMiddleware` and `UseEnrichAuthenticationMiddleware` SHALL extend `IApplicationBuilder`, so they work on a `WebApplication` and inside `UseWhen` and `Map` branches.

#### Scenario: The top level of the application

- GIVEN a `WebApplication` that calls the three extensions, WHEN a POST with a JSON body is handled, THEN the request log has its `RequestBody`

#### Scenario: A branch of the pipeline

- GIVEN an application that calls `UseEnrichRequestMiddleware()` inside `app.UseWhen(...)`, WHEN the application is built, THEN it compiles and the branch logs the request

### Requirement: The request log goes outside the exception handler

The README of `JorgeCostaMacia.Http.Serilog` SHALL register `UseSerilogRequestLogging` before `UseExceptionHandler` and before authentication, so the `RequestEnd` event has the status code that the client gets. `RequestLoggingOptions.WithDefaults()` SHALL add `UserName` to that event itself, because the scope of `UseEnrichAuthenticationMiddleware` has closed when the event is written.

#### Scenario: An exception that the handler maps to 404

- GIVEN the order of the README and an endpoint that throws an exception that the exception handler answers with 404, WHEN the request is handled, THEN `RequestEnd` has `StatusCode` 404 at level Warning

#### Scenario: A property of the application set after the request log

- GIVEN the order of the README and an application middleware after authentication that pushes `Tenant` to the `LogContext` and also sets it on `IDiagnosticContext`, WHEN the request is handled, THEN `RequestEnd` has `Tenant`

#### Scenario: The user of the request

- GIVEN the order of the README and an anonymous request, WHEN the request is handled, THEN `RequestEnd` has `UserName` = `anonymous`
