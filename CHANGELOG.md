# Changelog

Every released version, newest first. Each entry starts with what a consumer of these packages has to do, when there is something, then lists every change that reaches them. Changes to the docs, CI, tests or build alone are not listed. Up to 5.1.1, an entry listed only what to act on, and versions with nothing to act on were not listed.

## 5.1.0

The log messages are PascalCase event names: `Request End` is `RequestEnd`, `Request Fail` is `RequestFail` and `Request Crash` is `RequestCrash`. A query, a dashboard or an alert on the old text needs the new one.

## 5.0.0

The `JorgeCostaMacia.Http.*` packages continue here from http-net with the same ids, in a major because the exceptions the handlers map now come from `JorgeCostaMacia.DDD.Exception` 11.0.0 (ddd-dotnet): bump them together with it and rename `JorgeCostaMacia.Exception` to `JorgeCostaMacia.DDD.Exception` in your `using`s. Nothing else changes.
