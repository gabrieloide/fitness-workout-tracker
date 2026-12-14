namespace Workout_Tracker.DTO.Exercises
{
    public record ExerciseHistoryDTO(int WorkoutId, DateTime DateStart, int TotalSets, decimal MaxWeightKg, decimal TotalVolume);
}
