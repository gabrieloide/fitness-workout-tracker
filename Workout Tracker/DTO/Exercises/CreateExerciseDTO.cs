namespace Workout_Tracker.DTO.Exercises
{
    public record CreateExerciseDTO(
        string Name,
        int CategoryId,
        int MuscleGroupId
    );
}
