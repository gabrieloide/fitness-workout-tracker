using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Workout_Tracker.DTO;
using Workout_Tracker.DTO.Workout;
using Workout_Tracker.Filters;
using Workout_Tracker.Models;
using Asp.Versioning;
using Dapper;
using Npgsql;
using Workout_Tracker.DTO.Exercises;
using Microsoft.AspNetCore.Authorization;


namespace Workout_Tracker.Endpoints
{
    public static class WorkoutEnpoints
    {
        public static void MapWorkoutEndpoints(this IEndpointRouteBuilder app)
        {
            var versionSet = app.NewApiVersionSet()
                .HasApiVersion(new ApiVersion(1, 0))
                .HasApiVersion(new ApiVersion(2, 0))
                .ReportApiVersions()
                .Build();

            var group = app.MapGroup("/api/v{version:apiVersion}/workout")
                .WithApiVersionSet(versionSet);

            group.MapGet("/exercise/{exerciseId:int}/history", ExerciseHistoryEndpoint)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces<IEnumerable<ExerciseHistoryDTO>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithSummary("Get exercise history")
                .WithDescription("Retrieves the history of a specific exercise for the authenticated user, including total sets, max weight, and total volume.");

            group.MapPut("/{workoutId:int}", HandlePutWorkouts)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .WithSummary("Update a workout")
                .WithDescription("Updates an existing workout session for the authenticated user with concurrency control.");


            group.MapPost("/", HandleCreateWork)
                .RequireAuthorization()
                .AddEndpointFilter<IDempotencyFilter>()
                .MapToApiVersion(new ApiVersion(1, 0))
                .MapToApiVersion(new ApiVersion(2, 0))
                .Produces<ResponseWorkoutDTO>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithSummary("Create a new workout")
                .WithDescription("Creates a new workout session for the authenticated user with idempotency support.");

            group.MapGet("/", HandleGetWorkouts)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces<PageResponseDTO<ResponseWorkoutDTO>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithSummary("Get paginated workouts (v1)");

            group.MapGet("/", HandleGetWorkoutsV2)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(2, 0))
                .Produces<PageResponseDTO<ResponseWorkoutV2DTO>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithSummary("Get paginated workouts (v2)");

            group.MapDelete("/{workoutId:int}", HandleDeleteWorkout)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithSummary("Delete a workout")
                .WithDescription("Deletes an existing workout owned by the authenticated user.");

            group.MapGet("/scheduled", HandleGetScheduledWorkouts)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces<List<ResponseWorkoutDTO>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithSummary("Get scheduled workouts")
                .WithDescription("Lists upcoming workouts scheduled at or after the current UTC timestamp, ordered by start date.");

            group.MapPost("/{workoutId:int}/sets", HandleAddWorkoutSet)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces<ResponseSetDTO>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithSummary("Add a set to a workout");

            group.MapDelete("/{workoutId:int}/sets/{setId:int}", HandleDeleteWorkoutSet)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithSummary("Delete a set from a workout");

            group.MapGet("/{workoutId:int}/sets", HandleGetWorkoutWithSets)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces<ResponseWorkoutWithSetsDTO>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithSummary("Get a workout with its sets");

            group.MapGet("/exercises/{exerciseId:int}/history", ExerciseHistoryEndpoint)
                .RequireAuthorization()
                .MapToApiVersion(new ApiVersion(1, 0))
                .Produces<IEnumerable<ExerciseHistoryDTO>>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithSummary("Get exercise history");
        }
        private static readonly Func<WorkoutTrackerDb, int, int, int, IAsyncEnumerable<Workouts>>
            _listWorkouts = EF.CompileAsyncQuery(
                (WorkoutTrackerDb db, int userId, int cursor, int take) =>
                    db.Workouts
                      .Where(w => w.userId == userId && w.Id > cursor)
                      .OrderBy(w => w.Id)
                      .Take(take));


        public static async Task<IResult> ExerciseHistoryEndpoint(int exerciseId, NpgsqlDataSource dataSource, ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userIdClaim == null || !int.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            await using var conn =  await dataSource.OpenConnectionAsync();

            var response = await conn.QueryAsync<ExerciseHistoryDTO>(
                """
                SELECT w."Id" AS "WorkoutId",
                       w."DateStart" AS "DateStart",
                       COUNT(*)::int AS "TotalSets",
                       MAX(ws."WeightKg") AS "MaxWeightKg",
                       SUM(ws."WeightKg" * ws."Reps") AS "TotalVolume"
                FROM "Workouts" w
                INNER JOIN "WorkoutSets" ws ON ws."WorkoutId" = w."Id"
                WHERE w."userId" = @UserId AND ws."ExerciseId" = @ExerciseId
                GROUP BY w."Id", w."DateStart"
                ORDER BY w."DateStart" DESC
                """,
                new { ExerciseId = exerciseId, UserId = userId }
            );
            return Results.Ok(response);
        }
        public static async Task<IResult> HandleCreateWork(CreateWorkoutDTO dto, WorkoutTrackerDb db, ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            var workout = new Workouts
            {
                Name = dto.Name,
                Description = dto.Description,
                Note = dto.Note,
                Duration = dto.Duration,
                DateStart = dto.DateStart,
                DateEnd = dto.DateEnd,
                userId = userId
            };

            db.Workouts.Add(workout);
            await db.SaveChangesAsync();

            var response = new ResponseWorkoutDTO(
                workout.Id,
                workout.Name,
                workout.Version,
                workout.Description,
                workout.Note,
                workout.Duration,
                workout.DateStart,
                workout.DateEnd
                );

            return Results.Created($"/api/workouts/{workout.Id}", response);
        }
        private static async Task<(List<Workouts> Items, int? NextCursor, bool HasMore)?> GetWorkoutsDataAsync(
            WorkoutTrackerDb db,
            ClaimsPrincipal user,
            int? cursor,
            int pageSize)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out var userId))
            {
                return null;
            }

            // Sin cursor se usa 0: los Id empiezan en 1, asi que "Id > 0" deja pasar todo.
            var workouts = new List<Workouts>();
            await foreach (var workout in _listWorkouts(db, userId, cursor ?? 0, pageSize + 1))
            {
                workouts.Add(workout);
            }

            bool hasMore = workouts.Count > pageSize;
            if (hasMore)
            {
                workouts.RemoveAt(workouts.Count - 1);
            }

            int? nextCursor = hasMore && workouts.Count > 0 ? workouts.Last().Id : null;

            return (workouts, nextCursor, hasMore);
        }
        public static async Task<IResult> HandleGetWorkoutWithSets(WorkoutTrackerDb db, ClaimsPrincipal user, int workoutId, int? cursor, int pageSize = 10)
        {
            var data = await GetWorkoutsDataAsync(db, user, cursor, pageSize);
            if (data == null) return Results.Unauthorized();

            var workout = await db.Workouts
                .Include(w => w.Sets)
                .ThenInclude(s => s.Exercise)
                .FirstOrDefaultAsync(w => w.Id == workoutId && w.userId == int.Parse(user.FindFirst(ClaimTypes.NameIdentifier).Value ?? "0"));
            if (workout == null) return Results.NotFound();

            var response = new ResponseWorkoutWithSetsDTO(
                workout.Id,
                workout.Name,
                workout.Version,
                workout.Description,
                workout.Note,
                workout.Duration,
                workout.DateStart,
                workout.DateEnd,
                workout.Sets
                .Select(s => new ResponseSetDTO(
                    s.Id,
                    s.SetNumber,
                    s.WeightKg,
                    s.Reps,
                    s.ExerciseId,
                    s.Exercise.Name
                )).ToList()
            );

            return Results.Ok(response);
        }

        public static async Task<IResult> HandleGetWorkouts(WorkoutTrackerDb db, ClaimsPrincipal user, int? cursor, int pageSize = 10)
        {
            var data = await GetWorkoutsDataAsync(db, user, cursor, pageSize);
            if (data == null) return Results.Unauthorized();

            var dtos = data.Value.Items.Select(w => new ResponseWorkoutDTO(
                w.Id, w.Name, w.Version, w.Description, w.Note, w.Duration, w.DateStart, w.DateEnd
            )).ToList();

            return Results.Ok(new PageResponseDTO<ResponseWorkoutDTO>(dtos, data.Value.NextCursor, data.Value.HasMore));
        }
        public static async Task<IResult> HandlePutWorkouts(WorkoutTrackerDb db, ClaimsPrincipal user, int workoutId, UpdateWorkoutDTO dto, IAuthorizationService authServices)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }
            var workout = await db.Workouts.FirstOrDefaultAsync(w => w.Id == workoutId);
            if (workout == null)
            {
                return Results.NotFound();
            }
            var authResult = await authServices.AuthorizeAsync(user, workout, "WorkoutOwner");
            if(!authResult.Succeeded)
            {
                return Results.Forbid();
            }

            // Update the workout properties
            workout.Name = dto.Name;
            workout.Description = dto.Description;
            workout.Note = dto.Note;
            workout.Duration = dto.Duration;
            workout.DateStart = dto.DateStart;
            workout.DateEnd = dto.DateEnd;

            db.Entry(workout).Property(w => w.Version).OriginalValue = dto.Version;

            try
            {
                await db.SaveChangesAsync();
                return Results.NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Problem(statusCode: 409, detail: "The workout was updated by another process. Please refresh and try again.");
            }
        }
        public static async Task<IResult> HandleGetWorkoutsV2(WorkoutTrackerDb db, ClaimsPrincipal user, int? cursor, int pageSize = 10)
        {
            var data = await GetWorkoutsDataAsync(db, user, cursor, pageSize);
            if (data == null) return Results.Unauthorized();

            var dtos = data.Value.Items.Select(w => new ResponseWorkoutV2DTO(
                w.Id, w.Name, w.Version, w.Description, w.Note, w.Duration, w.DateStart, w.DateEnd
            )).ToList();

            return Results.Ok(new PageResponseDTO<ResponseWorkoutV2DTO>(dtos, data.Value.NextCursor, data.Value.HasMore));
        }

        private static async Task<(Workouts? Workout, IResult? Error)> AuthorizeWorkoutAsync(
            WorkoutTrackerDb db, ClaimsPrincipal user, IAuthorizationService authService, int workoutId)
        {
            var workout = await db.Workouts.FirstOrDefaultAsync(w => w.Id == workoutId);
            if (workout == null)
            {
                return (null, Results.NotFound());
            }

            var authResult = await authService.AuthorizeAsync(user, workout, "WorkoutOwner");
            if (!authResult.Succeeded)
            {
                return (null, Results.Forbid());
            }

            return (workout, null);
        }

        public static async Task<IResult> HandleDeleteWorkout(
            WorkoutTrackerDb db, ClaimsPrincipal user, int workoutId, IAuthorizationService authService)
        {
            var (workout, error) = await AuthorizeWorkoutAsync(db, user, authService, workoutId);
            if (error != null) return error;

            db.Workouts.Remove(workout!);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }

        public static async Task<IResult> HandleGetScheduledWorkouts(WorkoutTrackerDb db, ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            var now = DateTime.UtcNow;
            var scheduled = await db.Workouts
                .AsNoTracking()
                .Where(w => w.userId == userId && w.DateStart >= now)
                .OrderBy(w => w.DateStart)
                .Select(w => new ResponseWorkoutDTO(w.Id, w.Name, w.Version, w.Description, w.Note, w.Duration, w.DateStart, w.DateEnd))
                .ToListAsync();

            return Results.Ok(scheduled);
        }

        public static async Task<IResult> HandleAddWorkoutSet(
            WorkoutTrackerDb db, ClaimsPrincipal user, int workoutId, CreateWorkoutSetDTO dto, IAuthorizationService authService)
        {
            var (workout, error) = await AuthorizeWorkoutAsync(db, user, authService, workoutId);
            if (error != null) return error;

            var exercise = await db.Exercises.AsNoTracking().FirstOrDefaultAsync(e => e.Id == dto.ExerciseId);
            if (exercise == null)
            {
                return Results.BadRequest(new { message = "Exercise not found." });
            }

            var set = new WorkoutSets
            {
                WorkoutId = workout!.Id,
                ExerciseId = dto.ExerciseId,
                SetNumber = dto.SetNumber,
                WeightKg = dto.WeightKg,
                Reps = dto.Reps
            };

            db.WorkoutSets.Add(set);
            await db.SaveChangesAsync();

            var response = new ResponseSetDTO(set.Id, set.SetNumber, set.WeightKg, set.Reps, set.ExerciseId, exercise.Name);
            return Results.Created($"/api/v1/workout/{workoutId}/sets/{set.Id}", response);
        }

        public static async Task<IResult> HandleDeleteWorkoutSet(
            WorkoutTrackerDb db, ClaimsPrincipal user, int workoutId, int setId, IAuthorizationService authService)
        {
            var (_, error) = await AuthorizeWorkoutAsync(db, user, authService, workoutId);
            if (error != null) return error;

            var set = await db.WorkoutSets.FirstOrDefaultAsync(s => s.Id == setId && s.WorkoutId == workoutId);
            if (set == null)
            {
                return Results.NotFound();
            }

            db.WorkoutSets.Remove(set);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }
    }
}
