namespace Workout_Tracker.DTO
{
    public record PageResponseDTO<T>(
        List<T> PageElements,
        int? NextCursor,
        bool HasMore
        );
}
