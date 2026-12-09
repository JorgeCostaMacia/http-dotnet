# problem-details/validation-errors Specification

## Purpose

Gives each validation error of a response the JSON path of the field that failed, as the key and inside the message, so a client can match the error to the field it sent.

## Requirements

### Requirement: The key of an error is the JSON path of the field

The `errors` of a ProblemDetails body SHALL be keyed by the JSON path of each failed property, for a validation failure and for a request body that cannot be bound: each property name converted by the naming policy of the application, each collection index kept, and a name in brackets kept as the client sent it. A failure at the root of the body keeps the `request` key.

#### Scenario: A nested property

- GIVEN the camelCase policy and a failure on `Address.StreetName`, WHEN the error response is written, THEN its key in `errors` is `address.streetName`

#### Scenario: An item of a collection

- GIVEN the camelCase policy and a failure on `Lines[1].ProductName`, WHEN the error response is written, THEN its key in `errors` is `lines[1].productName`

#### Scenario: The snake_case policy

- GIVEN the snake_case policy and a failure on `Lines[0].ProductName`, WHEN the error response is written, THEN its key in `errors` is `lines[0].product_name`

#### Scenario: A nested value of the wrong type

- GIVEN the camelCase policy and the body `{"address":{"zip":"x"}}` for an `int` `Zip`, WHEN the request is bound, THEN the 400 response has the one key `address.zip` in `errors`

#### Scenario: A value of the wrong type in a collection item

- GIVEN the camelCase policy and the body `{"lines":[{"qty":1},{"qty":"x"}]}` for an `int` `Qty`, WHEN the request is bound, THEN the 400 response has the one key `lines[1].qty` in `errors`

#### Scenario: A required property missing in a collection item

- GIVEN the camelCase policy and the body `{"lines":[{"qty":1},{}]}` for a required `Qty`, WHEN the request is bound, THEN the 400 response has the one key `lines[1].qty` in `errors`

#### Scenario: Names sent in another case

- GIVEN the camelCase policy and the body `{"Address":{"Zip":"x"}}` for an `int` `Zip`, WHEN the request is bound, THEN the 400 response has the one key `address.zip` in `errors`

#### Scenario: A name in brackets

- GIVEN the camelCase policy and the body `{"tags":{"a b":"x"}}` for a `Dictionary<string, int>` `Tags`, WHEN the request is bound, THEN the 400 response has the one key `tags['a b']` in `errors`

#### Scenario: A value of the wrong type at the root

- GIVEN the camelCase policy and the body `[]` for an object, WHEN the request is bound, THEN the 400 response has the one key `request` in `errors`

### Requirement: The message names the JSON path of the field

Each message of `errors` SHALL name the JSON path of the field in place of the display name that FluentValidation quotes, and in place of the property name when the message quotes it. A message that quotes neither stays as it is.

#### Scenario: A message of FluentValidation

- GIVEN the camelCase policy and a `NotEmpty` rule on `FirstName` that fails, WHEN the error response is written, THEN the message under `firstName` starts with `'firstName' ` and does not contain `First Name`

#### Scenario: A message that quotes no name

- GIVEN a failure on `Email` with the message `The domain is not allowed.`, WHEN the error response is written, THEN the message under `email` is `The domain is not allowed.`

#### Scenario: A value of the wrong type

- GIVEN the camelCase policy and the body `{"address":{"zip":"x"}}` for an `int` `Zip`, WHEN the request is bound, THEN the message under `address.zip` is `'address.zip' has an invalid data type format.`

#### Scenario: A missing required property

- GIVEN the camelCase policy and the body `{"lines":[{"qty":1},{}]}` for a required `Qty`, WHEN the request is bound, THEN the message under `lines[1].qty` is `'lines[1].qty' must be present.`
