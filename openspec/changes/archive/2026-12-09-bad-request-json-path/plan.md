---
name: "bad-request-json-path"
description: "Keys the errors of a request body that cannot be bound by the full JSON path of the field, as the validation errors already are."
created_at: "2026-12-09T21:09:30Z"
story: "none"
created_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"
implemented_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"
last_implementation_at: "2026-12-09T21:13:55Z"
---

# The JSON path in the errors of a request body, for 8.0.0

## Goal

When a request body cannot be bound, `errors` is keyed by the last name of the path only: a wrong value in `address.zip` gives `zip`, and one in `lines[1].qty` gives `qty`. A client cannot tell which item failed, and two fields with the same name under different parents look the same. After this change these errors are keyed by the full JSON path, as the validation errors already are and as the spec and the README say.

## Decisions

- The key is the path that System.Text.Json reports, without its `$` root. Each property name in it goes through the naming policy of the application, as the last name does now: a body sent as `Address.Zip` gives `address.zip`, the key that a validation failure on the same field gives. An index stays as `[1]`, and a name in brackets (`['a b']`, a dictionary key) stays as the client sent it.
- A missing required property is keyed by the path of its parent object followed by its name: `lines[1]` and `qty` give `lines[1].qty`. At the root the key is the name alone, as now.
- A failure at the root (`$`, a body of the wrong type) keeps the `request` key and its message.
- Breaking: the keys and the messages of nested fields change, so the release is 8.0.0.
- Out of scope: the validation errors (already keyed by path), the wording of the messages, and the other branches of the handler (no body, unreadable JSON, unknown wording).

## Phases

### Phase 1: The full JSON path for a body that cannot be bound

A 400 for a nested field names the field by its full JSON path, as the key in `errors` and inside the message.

**Contracts**

No public type changes. The response changes:

```text
// 400 ProblemDetails, camelCase policy
{"address":{"zip":"x"}}           errors: { "address.zip": ["'address.zip' has an invalid data type format."] }   was "zip"
{"lines":[{"qty":1},{"qty":"x"}]} errors: { "lines[1].qty": ["'lines[1].qty' has an invalid data type format."] } was "qty"
{"lines":[{"qty":1},{}]}          errors: { "lines[1].qty": ["'lines[1].qty' must be present."] }                  was "qty"
{"age":"x"}                       errors: { "age": [...] }                                                         as before
```

**Tests**

- `BadHttpRequestExceptionHandlerTests`: an invalid value at a nested path, at an index, at a path sent in another case and at a name in brackets; a missing required property under a nested object and under an index; the root path keeps `request`. The existing tests of a root field keep passing.
- `ProblemDetailsOptionsExtensionsIntegrationTests`: a real request with a wrong value in a nested field, and one with a required property missing in a collection item, answer with the full path under the snake_case policy of the test host. They prove the paths that the runtime reports, which the unit tests build by hand.

- [x] In `BadHttpRequestExceptionHandler`, build the key from the whole `JsonException.Path`: drop the `$` root, convert each property name with the naming policy, and keep each index and each name in brackets. Use it for an invalid value, and as the prefix of each missing required property.
- [x] Add the unit tests, copying `Handle_WithAnInvalidPropertyType_NamesTheFieldFromTheJsonPath` and `Handle_WithMissingRequiredProperties_MapsEachFieldToItsOwnError` in `BadHttpRequestExceptionHandlerTests`.
- [x] Add the two integration tests, copying `WithDefaults_WithAnInvalidFieldTypeInTheBody_GroupsTheErrorByConvertedFieldName` and `WithDefaults_WithMissingRequiredProperties_GroupsAnErrorUnderEachConvertedFieldName`, with a `file` record that has a nested object and a list, and an endpoint for it.
- [x] In `src/JorgeCostaMacia.Http.ProblemDetails/README.md`, say that the errors of a `BadHttpRequestException` are keyed by the same JSON paths (lines 26 and 30), with an example of a nested field.
- [x] Run the build, the format check and the tests, and fix what fails.

## Next step

All phases are done and the change is archived. After this pull request is merged, merge the release pull request 8.0.0.
