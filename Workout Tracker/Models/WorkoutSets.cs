namespace Workout_Tracker.Models
{
    public class WorkoutSets
    {
        public int Id { get; set; }
        public int WorkoutId { get; set; }
        public Workouts Workout{ get; set; }
        public int ExerciseId { get; set; }
        public Exercises Exercise { get; set; }
        public int SetNumber { get; set; }
        public decimal WeightKg { get; set; }
        public int Reps { get; set; }
    }
}
