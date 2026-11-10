namespace Workout_Tracker.DTO
{
    public record ResponseSetDTO(
        int Id,
        int SetNumber,
        decimal WeightKg,
        int Reps,
        int ExerciseId,
        string ExerciseName
    );
}
