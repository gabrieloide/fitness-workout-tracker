namespace Workout_Tracker.DTO.Auth
{
    public record AuthResponseDTO(string Token, UserDTO User, string RefreshToken);
}
