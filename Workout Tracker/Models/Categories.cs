namespace Workout_Tracker.Models
{
    public class Categories
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<Exercises> Exercises { get; set; }
    }
}