using Workout_Tracker.DTO;
using Workout_Tracker.Models;
using Microsoft.EntityFrameworkCore;
using Workout_Tracker.Services;
using Workout_Tracker.DTO.Auth;

namespace Workout_Tracker.Endpoints
{
    public static class AuthEndpoints
    {
        public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api/auth");
            group.MapPost("/register", HandleRegister);
            group.MapPost("/login", HandleLogin);
        }
        public static async Task<IResult> HandleRegister(RegisterDTO registerDTO, WorkoutTrackerDb db)
        {
            var existingUser = await db.Users.FirstOrDefaultAsync(u => u.Email == registerDTO.Email);
            if (existingUser != null)
            {
                return Results.BadRequest(new { message = "User already exists" });
            }

            var newUser = new Users
            {
                Name = registerDTO.Name,
                Email = registerDTO.Email,
                Password = registerDTO.Password
            };

            db.Users.Add(newUser);
            await db.SaveChangesAsync();

            var userDto = new UserDTO(newUser.Id, newUser.Name, newUser.Email);
            return Results.Created($"/api/users/{newUser.Id}", userDto);
        }
        public static async Task<IResult> HandleLogin(LoginDTO loginDTO, WorkoutTrackerDb db, TokenService tokenService)
        {
            // Check if the user exists
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == loginDTO.Email && u.Password == loginDTO.Password);
            if (user == null)
            {
                return Results.BadRequest(new { message = "Invalid email or password" });
            }

            var token = tokenService.GenerateToken(user);
            var u = new UserDTO(user.Id, user.Name, user.Email);


            return Results.Ok(new AuthResponseDTO(token, u));
        }
    }
}
