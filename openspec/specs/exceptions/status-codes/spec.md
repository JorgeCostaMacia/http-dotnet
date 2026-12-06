# exceptions/status-codes Specification

## Purpose

Gives each unhandled exception the HTTP status code that says who failed, so a fault of the server never answers as a fault of the client.

## Requirements

### Requirement: A cancellation that reaches the selector is a server failure

`DefaultStatusCodeSelector` SHALL map an `OperationCanceledException`, and so a `TaskCanceledException`, to 500. When the client aborts, ASP.NET Core sets 499 itself and never calls the selector, so the only cancellation that reaches it is a timeout of the server.

#### Scenario: A timeout of the server

- GIVEN an endpoint that throws `TaskCanceledException` when its own timeout expires, WHEN a client calls it, THEN the response is 500

#### Scenario: An operation cancelled by the server

- GIVEN an endpoint that throws `OperationCanceledException`, WHEN a client calls it, THEN the response is 500

### Requirement: A denied file is a server failure

`DefaultStatusCodeSelector` SHALL map an `UnauthorizedAccessException` to 500, because .NET throws it for a denied file or folder. Authorization answers 401 and 403 without an exception, and a business rule that forbids throws a `DomainException` with 403.

#### Scenario: A folder without write permission

- GIVEN an endpoint that throws `UnauthorizedAccessException`, WHEN a client calls it, THEN the response is 500

#### Scenario: A domain rule that forbids

- GIVEN an endpoint that throws a `DomainException` with `AggregateHttpCode` 403, WHEN a client calls it, THEN the response is 403
