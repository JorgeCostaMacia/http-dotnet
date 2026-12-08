# exceptions/logging Specification

## Purpose

Fixes the log line that the exception handler writes for each exception, so an expected failure and an unexpected one share one message and differ by level.

## Requirements

### Requirement: One message for every exception

The `ExceptionHandler` SHALL log every exception with the message `RequestFail`, with the exception as structured data.

#### Scenario: A domain exception

- GIVEN an endpoint that throws a `DomainException`, WHEN the request runs, THEN the handler logs `RequestFail`

#### Scenario: An unexpected exception

- GIVEN an endpoint that throws `InvalidOperationException`, WHEN the request runs, THEN the handler logs `RequestFail`

### Requirement: The level is the outcome

The `ExceptionHandler` SHALL log a `DomainException`, a `BadHttpRequestException` or a FluentValidation `ValidationException` at Warning, and any other exception at Error.

#### Scenario: An expected exception is Warning

- GIVEN an endpoint that throws a `DomainException`, WHEN the request runs, THEN the `RequestFail` line has the level Warning

#### Scenario: An unexpected exception is Error

- GIVEN an endpoint that throws `InvalidOperationException`, WHEN the request runs, THEN the `RequestFail` line has the level Error
