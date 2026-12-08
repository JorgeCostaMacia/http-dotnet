---
name: "log-request-fail-by-level"
description: "Logs every exception of the exception handler as RequestFail, at Warning for an expected exception and at Error for any other."
created_at: "2026-12-08T15:50:00Z"
story: "none"

created_by:
  tool: "Claude Code"
  model:
    name: "Claude Opus"
    version: "5.5"
    reasoning_effort: "low"
---

# Log RequestFail by level

## Goal

The exception handler wrote `RequestFail` at Warning for an expected exception and `RequestCrash` at Error for any other. The `logging` principle gives the outcomes of one operation one message and tells them apart by level, and the bus libraries already do that with `HandlerFailed` at Warning or Error. After this change, an alert on unexpected exceptions is `RequestFail` at level Error.

## Decisions

- The message is `RequestFail` for both. The discarded alternative is to keep `RequestCrash`, which makes the HTTP logs the only ones that split one operation by message.
- The levels and the properties of the line do not change.
- Out of scope: the request line `RequestEnd`, which already splits by level.

## Phases

### Phase 1: One message, the level as the outcome

The handler logs `RequestFail` for every exception, with its test, its README and the spec.

**Contracts**

```text
// Log line of JorgeCostaMacia.Http.Exception.Serilog.Infrastructure.ExceptionHandler
RequestFail at Warning   // DomainException, BadHttpRequestException, FluentValidation.ValidationException
RequestFail at Error     // any other exception (was RequestCrash)
```

**Tests**

- `ExceptionHandlerIntegrationTests`: a domain exception gives `RequestFail` at Warning, and an unexpected exception gives `RequestFail` at Error, through the real pipeline into a Serilog sink.

- [x] Log `RequestFail` at Error for an unexpected exception in `ExceptionHandler`.
- [x] Assert `RequestFail` at Error in `ExceptionHandlerIntegrationTests`, and update the package README.
- [x] Run the build, the format check and the tests, and fix what fails.

## Next step

Nothing: the change is implemented and archived in the same pull request.
