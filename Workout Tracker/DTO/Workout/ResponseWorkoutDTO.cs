namespace Workout_Tracker.DTO.Workout
{
    public record ResponseWorkoutDTO(
        int Id,
        string Name,
        uint Version,
        string? Description,
        string? Note,
        int Duration,
        DateTime DateStart,
        DateTime DateEnd
        );
}
