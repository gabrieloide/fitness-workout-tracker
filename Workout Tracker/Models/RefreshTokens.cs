namespace Workout_Tracker.Models
{
    public class RefreshTokens
    {
        public int Id { get; set; }
        public string TokenHash { get; set; }
        public int UserId { get; set; }
        public Users User { get; set; } = null;
        public Guid FamilyId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokeAt { get; set; }
        public string? ReplacedByTokenHash { get; set; }
    }
}