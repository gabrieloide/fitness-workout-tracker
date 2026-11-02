# Fitness Workout Tracker

REST API for tracking workouts, built with ASP.NET Core Minimal APIs on .NET 10, EF Core 10 and PostgreSQL.

## Features

- JWT authentication and per-user data isolation
- Cursor (keyset) pagination
- Idempotent POST requests through an `Idempotency-Key` header
- API versioning (v1 and v2 side by side) with OpenAPI 3.1 documents and a Scalar UI
- RFC 7807 ProblemDetails error responses with a global exception handler
- Composite PostgreSQL indexes validated with `EXPLAIN ANALYZE`
- Optimistic concurrency with PostgreSQL `xmin` row versions and 409 Conflict responses

## Run locally

1. Install .NET 10 SDK and PostgreSQL.
2. Copy `Workout Tracker/appsettings.example.json` to `Workout Tracker/appsettings.json` and set your database password and a random JWT secret (32+ characters).
3. Apply migrations: `dotnet ef database update --project "Workout Tracker"`.
4. Run: `dotnet run --project "Workout Tracker"`.
5. Open `/scalar/v1` for the interactive docs, or use `Workout Tracker/requests.http`.
