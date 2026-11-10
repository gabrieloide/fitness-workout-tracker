namespace Workout_Tracker.DTO.Workout
{
    public record ResponseWorkoutWithSetsDTO(
        int Id,
        string Name,
        uint Version,
        string? Description,
        string? Note,
        int Duration,
        DateTime DateStart,
        DateTime DateEnd,
        IEnumerable<ResponseSetDTO> Sets
    );
}
