namespace Workout_Tracker.DTO.Workout
{
    public record CreateWorkoutSetDTO(
        int ExerciseId,
        int SetNumber,
        decimal WeightKg,
        int Reps
    );
}
