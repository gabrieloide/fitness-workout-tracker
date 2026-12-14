using Microsoft.EntityFrameworkCore;
using Workout_Tracker.DTO.Exercises;
using Microsoft.Extensions.Caching.Hybrid;

namespace Workout_Tracker.Endpoints
{
    public static class ExerciseEndpoints
    {

        const string CacheKey = "exercises:all";
        public static void MapExerciseEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/exercises").WithTags("Exercises");
            group.MapGet("/", GetAllExercises)
                .WithName("GetAllExercises")
                .Produces<List<ExerciseDTO>>(StatusCodes.Status200OK);
            group.MapGet("/{id:int}", GetExerciseById)
                .WithName("GetExerciseById")
                .Produces<ExerciseDTO>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound);
            group.MapPost("/", CreateExercise)
                .WithName("CreateExercise")
                .Accepts<CreateExerciseDTO>("application/json")
                .Produces<ExerciseDTO>(StatusCodes.Status201Created);
            group.MapPut("/{id:int}", UpdateExercise)
                .WithName("UpdateExercise")
                .Accepts<CreateExerciseDTO>("application/json")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound);
            group.MapDelete("/{id:int}", DeleteExercise)
                .WithName("DeleteExercise")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound);
        }
        private static async Task<IResult> CreateExercise(CreateExerciseDTO exerciseDTO, WorkoutTrackerDb db, HybridCache cache, CancellationToken ct)
        {
            var exercise = new Models.Exercises
            {
                Name = exerciseDTO.Name,
                CategoryId = exerciseDTO.CategoryId,
                MuscleGroupId = exerciseDTO.MuscleGroupId
            };
            db.Exercises.Add(exercise);
            await db.SaveChangesAsync(ct);
            await cache.RemoveAsync(CacheKey, ct);
            var exerciseResponse = new ExerciseDTO(exercise.Id, exercise.Name, exercise.CategoryId, exercise.MuscleGroupId);
            return Results.Created($"/api/exercises/{exercise.Id}", exerciseResponse);
        }
        private static async Task<IResult> GetExerciseById(int id, WorkoutTrackerDb db, CancellationToken ct)
        {
            var exercise = await db.Exercises.AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new ExerciseDTO(e.Id, e.Name, e.CategoryId, e.MuscleGroupId))
                .FirstOrDefaultAsync(ct);

            return exercise is null ? Results.NotFound() : Results.Ok(exercise);
        }

        private static async Task<IResult> UpdateExercise(int id, CreateExerciseDTO exerciseDTO, WorkoutTrackerDb db, HybridCache cache, CancellationToken ct)
        {
            var exercise = await db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (exercise is null)
            {
                return Results.NotFound();
            }

            exercise.Name = exerciseDTO.Name;
            exercise.CategoryId = exerciseDTO.CategoryId;
            exercise.MuscleGroupId = exerciseDTO.MuscleGroupId;

            await db.SaveChangesAsync(ct);
            await cache.RemoveAsync(CacheKey, ct);
            return Results.NoContent();
        }

        private static async Task<IResult> DeleteExercise(int id, WorkoutTrackerDb db, HybridCache cache, CancellationToken ct)
        {
            var exercise = await db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (exercise is null)
            {
                return Results.NotFound();
            }

            db.Exercises.Remove(exercise);
            await db.SaveChangesAsync(ct);
            await cache.RemoveAsync(CacheKey, ct);
            return Results.NoContent();
        }

        private static async Task<IResult> GetAllExercises(HybridCache cache, WorkoutTrackerDb db, CancellationToken ct)
        {
            var exercises = await cache.GetOrCreateAsync(CacheKey, async cancel =>
            {
                var items = await db.Exercises.AsNoTracking().OrderBy(e => e.Id).Select(e => new ExerciseDTO
                (
                    e.Id,
                    e.Name,
                    e.CategoryId,
                    e.MuscleGroupId
                )).ToListAsync(cancel);
                return items;

            }, options: new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromSeconds(30)
            }, cancellationToken: ct);

            return Results.Ok(exercises);
        }
    }
}
