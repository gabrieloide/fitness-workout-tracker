namespace Workout_Tracker.Models
{
    public class Workouts
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public uint Version { get; set; }
        public int userId { get; set; }
        public Users User { get; set; }
        public string? Description { get; set; }
        public string? Note { get; set; }
        public int Duration { get; set; } // Duration in minutes
        public DateTime DateStart { get; set; }
        public DateTime DateEnd { get; set; }
        public List<WorkoutSets> Sets { get; set; } = new();

    }
}