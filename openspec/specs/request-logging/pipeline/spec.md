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
