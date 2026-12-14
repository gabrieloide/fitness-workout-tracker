namespace Workout_Tracker.DTO.Exercises
{
    public record ExerciseDTO(
        int Id,
        string Name,
        int CategoryId,
        int MuscleGroupId
    );
}
