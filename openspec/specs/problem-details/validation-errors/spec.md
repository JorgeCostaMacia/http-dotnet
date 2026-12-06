# problem-details/validation-errors Specification

## Purpose

Gives each validation error of a response the JSON path of the field that failed, as the key and inside the message, so a client can match the error to the field it sent.

## Requirements

### Requirement: The key of an error is the JSON path of the field

The `errors` of a ProblemDetails body SHALL be keyed by the JSON path of each failed property: each segment converted by the naming policy of the application, and each collection index kept.

#### Scenario: A nested property

- GIVEN the camelCase policy and a failure on `Address.StreetName`, WHEN the error response is written, THEN its key in `errors` is `address.streetName`

#### Scenario: An item of a collection

- GIVEN the camelCase policy and a failure on `Lines[1].ProductName`, WHEN the error response is written, THEN its key in `errors` is `lines[1].productName`

#### Scenario: The snake_case policy

- GIVEN the snake_case policy and a failure on `Lines[0].ProductName`, WHEN the error response is written, THEN its key in `errors` is `lines[0].product_name`

### Requirement: The message names the JSON path of the field

Each message of `errors` SHALL name the JSON path of the field in place of the display name that FluentValidation quotes, and in place of the property name when the message quotes it. A message that quotes neither stays as it is.

#### Scenario: A message of FluentValidation

- GIVEN the camelCase policy and a `NotEmpty` rule on `FirstName` that fails, WHEN the error response is written, THEN the message under `firstName` starts with `'firstName' ` and does not contain `First Name`

#### Scenario: A message that quotes no name

- GIVEN a failure on `Email` with the message `The domain is not allowed.`, WHEN the error response is written, THEN the message under `email` is `The domain is not allowed.`
