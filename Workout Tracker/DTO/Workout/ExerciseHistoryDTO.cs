namespace Workout_Tracker.DTO.Workout
{
    public record ExerciseHistoryDTO(int WorkoutId, DateTime DateStart, int TotalSets, decimal MaxWeightKg, decimal TotalVolume);
}
