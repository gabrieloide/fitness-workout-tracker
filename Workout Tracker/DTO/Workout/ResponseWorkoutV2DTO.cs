namespace Workout_Tracker.DTO.Workout
{
    public record ResponseWorkoutV2DTO(
        int Id,
        string Name,
        uint Version,
        string? Description,
        string? Comments,
        int DurationMinutes,
        DateTime DateStart,
        DateTime DateEnd
    );
}
