namespace Workout_Tracker.Models
{
    public class Exercises
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int CategoryId { get; set; }
        public Categories Category { get; set; } = null;
        public int MuscleGroupId { get; set; }
        public MuscleGroups MuscleGroup { get; set; } = null;
        public List<WorkoutSets> Sets { get; set; } = new();

    }
}
