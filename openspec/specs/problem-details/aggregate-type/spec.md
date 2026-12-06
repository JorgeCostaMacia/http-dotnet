# problem-details/aggregate-type Specification

## Purpose

Gives the `aggregateType` of an error response the short name of the exception type, the same name that ddd-dotnet writes in the message of the exception.

## Requirements

### Requirement: The aggregate type is the short name of the type

The ProblemDetails body of a `DomainException` SHALL have in `aggregateType` the short name of its `AggregateType`, as `Type.Name` gives it: without the generic arguments, the namespace and the declaring type.

#### Scenario: A type in a namespace

- GIVEN a domain exception with `AggregateType` `Shop.Orders.OrderNotFoundException`, WHEN its error response is written, THEN `aggregateType` is `OrderNotFoundException`

#### Scenario: A nested type

- GIVEN a domain exception with `AggregateType` `Shop.Orders.Errors+OrderNotFoundException`, WHEN its error response is written, THEN `aggregateType` is `OrderNotFoundException`

#### Scenario: A generic type

- GIVEN a domain exception with `AggregateType` ``Shop.NotFoundException`1[[Shop.Order, Shop, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]]``, WHEN its error response is written, THEN `aggregateType` is ``NotFoundException`1``
