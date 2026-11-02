namespace Workout_Tracker.DTO.Workout
{
    public record CreateWorkoutDTO(
        string Name,
        string? Description,
        string? Note,
        int Duration,
        DateTime DateStart,
        DateTime DateEnd
        );
}
