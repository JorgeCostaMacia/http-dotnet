# problem-details/customization Specification

## Purpose

Keeps the ProblemDetails customization that the application sets, so the defaults of the package add to it and never replace it.

## Requirements

### Requirement: The customization of the application runs after the defaults

`ProblemDetailsOptions.WithDefaults()` SHALL keep a `CustomizeProblemDetails` that the application set before the call, and run it after the defaults, so it can add fields or change them.

#### Scenario: The application adds a field

- GIVEN an application that sets `CustomizeProblemDetails` to add `tenant` = `shop` and then calls `WithDefaults()`, WHEN an error response is written, THEN it has `tenant` = `shop` and also `requestId`, `traceId` and `nodeId`

#### Scenario: The application changes a default

- GIVEN an application that sets `CustomizeProblemDetails` to write `nodeId` = `replica-1` and then calls `WithDefaults()`, WHEN an error response is written, THEN `nodeId` is `replica-1`

### Requirement: The defaults keep what the endpoint set

`ProblemDetailsOptions.WithDefaults()` SHALL set `instance` to the method and the path of the request only when the response has no `instance`, and SHALL write no `errors` key of its own on an `HttpValidationProblemDetails`, which carries its own `errors`.

#### Scenario: The endpoint sets instance

- GIVEN an endpoint that returns `Results.Problem(instance: "/orders/42", statusCode: 409)`, WHEN the response is written, THEN `instance` is `/orders/42`

#### Scenario: A validation problem result

- GIVEN an endpoint that returns `Results.ValidationProblem` with `name` = `required`, WHEN the response is written, THEN the body has one `errors` key, with `name` = `required`
