# request-logging/request-body Specification

## Purpose

Logs the body of a request as text only when it is text, and up to a limit, so an upload never fills the memory of the service or the log store.

## Requirements

### Requirement: Only a text body is read

The `RequestBody` property of the request log SHALL hold the body of a POST, PUT or PATCH request only when its media type is JSON (`application/json` or a `+json` suffix), XML (`application/xml` or a `+xml` suffix), `text/*` or `application/x-www-form-urlencoded`. Any other body is not read, and `RequestBody` is `[<media type>, <size> bytes]`.

#### Scenario: A multipart upload

- GIVEN a POST with `multipart/form-data; boundary=x` and a body of 10 bytes, WHEN it is logged, THEN `RequestBody` is `[multipart/form-data, 10 bytes]`

#### Scenario: A body without a content type

- GIVEN a POST with no content type and a body of 10 bytes, WHEN it is logged, THEN `RequestBody` is `[no content type, 10 bytes]`

#### Scenario: An XML body

- GIVEN a POST with `application/soap+xml` and the body `<a/>`, WHEN it is logged, THEN `RequestBody` is `<a/>`

### Requirement: A text body is logged up to 1 MB

A text body SHALL be logged up to 1,048,576 bytes. A longer one is cut there and ends with `…[truncated, <size> bytes]`, where size is the whole size of the body. The endpoint still reads the whole body.

#### Scenario: A body 10 bytes over the limit

- GIVEN a `text/plain` body of 1,048,586 bytes, WHEN it is logged, THEN `RequestBody` is its first 1,048,576 bytes followed by `…[truncated, 1048586 bytes]`

#### Scenario: A body at the limit

- GIVEN a `text/plain` body of 1,048,576 bytes, WHEN it is logged, THEN `RequestBody` is the whole body, with no marker

### Requirement: Only a body with a Content-Length is read

The request log SHALL read a body only when the request carries a positive `Content-Length`. A request without it, such as a chunked one, has an empty `RequestBody`. A GET request has an empty `RequestBody` too.

#### Scenario: A chunked JSON body

- GIVEN a POST with `application/json`, a body and no `Content-Length`, WHEN it is logged, THEN `RequestBody` is empty and the endpoint still reads the body
