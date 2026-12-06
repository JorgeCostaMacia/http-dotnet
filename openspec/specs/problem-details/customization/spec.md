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
