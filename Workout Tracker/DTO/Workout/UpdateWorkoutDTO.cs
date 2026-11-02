namespace Workout_Tracker.DTO.Workout
{
    public record UpdateWorkoutDTO
    (
        string Name,
        string Description,
        string Note,
        int Duration,
        DateTime DateStart,
        DateTime DateEnd,
        uint Version
    );
}
