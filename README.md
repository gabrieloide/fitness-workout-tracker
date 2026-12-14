# Fitness Workout Tracker API

Production oriented REST API for managing workouts, exercise catalogs, workout sets, and training progress. Built with ASP.NET Core Minimal APIs on .NET 10, Entity Framework Core 10, Dapper, PostgreSQL, and Redis.

![Workout Tracker System Architecture](docs/architecture.png)

## Verified Benchmarks and Measurements

| Area | Measurement Setup | Observed Result |
| :--- | :--- | :--- |
| Composite Indexing | 1.5M seeded `WorkoutSets` (`EXPLAIN ANALYZE`) | `0.209 ms` (`362` pages) vs `40.0 ms` (`12,260` pages) without composite indexes |
| Compiled Queries + Keyset | `5,000` workouts per user (`Bench`, `4,000` runs) | `~0.55 ms` with `(userId, Id)` index and `EF.CompileAsyncQuery` |
| `HybridCache` Stampede | `20` concurrent `GET /api/exercises` on cold cache | `20x 200 OK`, `1` SQL `SELECT` (`19 ms`) to PostgreSQL, Redis L2 populated (`TTL 300s`) |
| Optimistic Concurrency | `10` simultaneous `PUT /api/v1/workout/{id}` with same `xmin` | `1x 204 NoContent`, `9x 409 Conflict` |
| Auth &amp; OWASP Security | Live E2E against PostgreSQL | `Argon2id` (`19 MiB`), `401` on refresh token reuse + family revocation, `403` on cross user `PUT` |

## Interactive OpenAPI Documentation (Scalar)

![Workout Tracker OpenAPI Documentation](docs/scalar-v1.png)

## Architecture and Engineering Highlights

### API Design and Contracts
* **ASP.NET Core Minimal APIs (.NET 10)** organized by domain (`AuthEndpoints`, `WorkoutEnpoints`, `ExerciseEndpoints`).
* **API Versioning (`Asp.Versioning.Http`)**: side by side `v1` and `v2` endpoints (`/api/v1/workout`, `/api/v2/workout`) with independent contracts.
* **OpenAPI and Scalar**: segregated OpenAPI documents (`/openapi/v1.json`, `/openapi/v2.json`) and interactive documentation at `/scalar/v1`.
* **Keyset (Cursor) Pagination**: constant time pagination over indexed `(userId, Id)` keys without `COUNT(*)` overhead.
* **Idempotency Filter (`IEndpointFilter`)**: prevents duplicate workout creation on retries via the `Idempotency-Key` header backed by `IMemoryCache`.
* **RFC 7807 `ProblemDetails`**: global `IExceptionHandler` and standardized error responses.

### Persistence and Performance
* **PostgreSQL + EF Core 10 + Dapper**: EF Core handles transactional writes and migrations; Dapper (`NpgsqlDataSource`) powers read heavy analytical history queries (`GET /api/v1/workout/exercises/{exerciseId}/history`).
* **Composite Indexes and Compiled Queries**: indexed `(userId, DateStart)`, `(userId, Id)`, and `(WorkoutId, ExerciseId)` paired with `EF.CompileAsyncQuery` on hot list paths.
* **Optimistic Concurrency**: mapped PostgreSQL `xmin` system column with `IsRowVersion()`, returning `409 Conflict` on stale updates.
* **Distributed Caching with `HybridCache`**: two tier L1 (in memory, 30 s) and L2 (Redis via `StackExchangeRedis`, 5 min) caching on the exercise catalog with built in stampede protection (`GetOrCreateAsync`) and explicit invalidation on mutations.

### Security (OWASP API Top 10)
* **Password Hashing with `Argon2id`**: salted (`16` byte random salt), memory hard key derivation (`19 MiB`, `2` iterations) verified in constant time via `CryptographicOperations.FixedTimeEquals`.
* **Short Lived JWT + Rotating Refresh Tokens**: `15` minute JWT access tokens paired with `SHA256` hashed refresh tokens stored in PostgreSQL, supporting token rotation, reuse detection with automatic family revocation (`FamilyId`), and explicit logout revocation.
* **Resource Based Authorization (`IAuthorizationService`)**: `WorkoutOwnerHandler` enforces resource ownership before updating, deleting, or modifying sets on any workout (`403 Forbidden` on cross user attempts).
* **Mass Assignment Protection**: immutable `record` DTOs on all write endpoints.
* **Security Headers and Strict CORS**: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Content-Security-Policy` on `/api/*`, `UseHsts()` outside development, and an explicit origin allowlist CORS policy.

## Endpoints Overview

### Authentication (`/api/auth`)
* `POST /api/auth/register`: register a new user (Argon2id hashed password).
* `POST /api/auth/login`: issue a 15 minute JWT and a 7 day refresh token.
* `POST /api/auth/refresh`: rotate refresh token and detect token reuse.
* `POST /api/auth/logout`: revoke the active refresh token family.

### Workouts (`/api/v1/workout`, `/api/v2/workout`)
* `GET /api/v1/workout` and `GET /api/v2/workout`: cursor paginated workouts for the authenticated user.
* `GET /api/v1/workout/scheduled`: upcoming workouts ordered by start date.
* `POST /api/v1/workout`: create a workout (requires `Idempotency-Key` header).
* `PUT /api/v1/workout/{workoutId}`: update a workout with `xmin` concurrency check and ownership policy.
* `DELETE /api/v1/workout/{workoutId}`: delete an owned workout.
* `GET /api/v1/workout/{workoutId}/sets`: retrieve a workout with its sets.
* `POST /api/v1/workout/{workoutId}/sets`: add a set to an owned workout.
* `DELETE /api/v1/workout/{workoutId}/sets/{setId}`: remove a set from an owned workout.
* `GET /api/v1/workout/exercises/{exerciseId}/history`: exercise volume, max weight, and set history via Dapper.

### Exercises (`/api/exercises`)
* `GET /api/exercises`: list all exercises (`HybridCache` L1 + Redis L2).
* `GET /api/exercises/{id}`: get exercise details by ID.
* `POST /api/exercises`: create an exercise and invalidate cache.
* `PUT /api/exercises/{id}`: update an exercise and invalidate cache.
* `DELETE /api/exercises/{id}`: delete an exercise and invalidate cache.

## Run Locally

1. Install **.NET 10 SDK**, **PostgreSQL**, and **Redis** (for example `docker run -d --name redis-dev -p 6379:6379 redis:7-alpine`).
2. Copy `Workout Tracker/appsettings.example.json` to `Workout Tracker/appsettings.json` and configure your PostgreSQL connection string and a random JWT signing key (32+ characters).
3. Apply database migrations:
   ```bash
   dotnet ef database update --project "Workout Tracker"
   ```
4. Run the API:
   ```bash
   dotnet run --project "Workout Tracker"
   ```
5. Open `/scalar/v1` in your browser for interactive OpenAPI documentation, or use `Workout Tracker/requests.http`.
