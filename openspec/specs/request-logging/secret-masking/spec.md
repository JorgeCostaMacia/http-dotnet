# request-logging/secret-masking Specification

## Purpose

Keeps passwords, tokens and keys that a client sends out of the request log, while the rest of the body and the query string stay whole.

## Requirements

### Requirement: The value of a secret field is hidden

In a JSON body, a form body and the query string, the request log SHALL write `***` in place of the value of each field whose name, in any case and without `-` or `_`, contains `password`, `passwd`, `pwd`, `secret`, `token`, `apikey`, `authorization` or `credential`. The name and the rest of the text stay as they are. A value that is an object or an array is hidden whole.

#### Scenario: A JSON login

- GIVEN a JSON body `{"user":"ana","password":"hunter2"}`, WHEN it is logged, THEN `RequestBody` is `{"user":"ana","password":"***"}`

#### Scenario: A nested secret

- GIVEN a JSON body `{"auth":{"clientSecret":"s","scope":"x"}}`, WHEN it is logged, THEN `RequestBody` is `{"auth":{"clientSecret":"***","scope":"x"}}`

#### Scenario: An object as the value

- GIVEN a JSON body `{"credentials":{"user":"u","pass":[1,2]},"n":2}`, WHEN it is logged, THEN `RequestBody` is `{"credentials":"***","n":2}`

#### Scenario: A form body

- GIVEN a form body `grant_type=client_credentials&client_secret=s3cr3t`, WHEN it is logged, THEN `RequestBody` is `grant_type=client_credentials&client_secret=***`

#### Scenario: A token in the query string

- GIVEN the query string `?page=2&access_token=abc`, WHEN the request is logged, THEN `RequestQueryString` is `?page=2&access_token=***`

#### Scenario: A JSON body cut at the limit

- GIVEN a JSON body cut inside the value of `password`, WHEN it is logged, THEN that value is `***` and the text before it stays

#### Scenario: A secret word inside a value

- GIVEN a JSON body `{"note":"the \"password\": is not here"}`, WHEN it is logged, THEN `RequestBody` is the same text

#### Scenario: A field name with an escape

- GIVEN a JSON body `{"p\u0061ssword":"hunter2"}`, which System.Text.Json binds as `password`, WHEN it is logged, THEN `RequestBody` is `{"p\u0061ssword":"***"}`
