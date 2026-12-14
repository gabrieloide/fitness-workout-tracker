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
            group.MapPost("/refresh", HandleRefreshToken);
            group.MapPost("/logout", HandleLogout);
        }
        public static async Task<IResult> HandleRegister(RegisterDTO registerDTO, WorkoutTrackerDb db, PasswordHasher passwordHasher)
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
                Password = passwordHasher.Hash(registerDTO.Password)
            };

            db.Users.Add(newUser);
            await db.SaveChangesAsync();

            var userDto = new UserDTO(newUser.Id, newUser.Name, newUser.Email);
            return Results.Created($"/api/users/{newUser.Id}", userDto);
        }
        public static async Task<IResult> HandleLogout(RefreshRequestDTO dto, WorkoutTrackerDb db, TokenService tokenService)
        {
            var refreshTokenHash = tokenService.HashToken(dto.RefreshToken);
            var existingRefreshToken = await db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == refreshTokenHash);

            if (existingRefreshToken == null)
            {
                return Results.NotFound(new { message = "Refresh token not found" });
            }

            var refreshTokens = await db.RefreshTokens
                .Where(rt => rt.FamilyId == existingRefreshToken.FamilyId && rt.RevokeAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(rt => rt.RevokeAt, DateTime.UtcNow));

            await db.SaveChangesAsync();
            return Results.Ok(new { message = "User logged out successfully" });
        }
        public static async Task<IResult> HandleLogin(LoginDTO loginDTO, WorkoutTrackerDb db, TokenService tokenService, PasswordHasher passwordHasher)
        {
            // Check if the user exists
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == loginDTO.Email);
            if (user == null || !passwordHasher.Verify(loginDTO.Password, user.Password))
            {
                return Results.BadRequest(new { message = "Invalid email or password" });
            }

            var token = tokenService.GenerateToken(user);
            var refreshToken = tokenService.GenerateRefreshToken();
            var tokenHash = tokenService.HashToken(refreshToken);
            var refreshTokenEntity = new RefreshTokens
            {
                Id = 0,
                TokenHash = tokenHash,
                UserId = user.Id,
                FamilyId = Guid.NewGuid(),
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                RevokeAt = null,
                ReplacedByTokenHash = null
            };
            db.RefreshTokens.Add(refreshTokenEntity);
            await db.SaveChangesAsync();
            var u = new UserDTO(user.Id, user.Name, user.Email);


            return Results.Ok(new AuthResponseDTO(token, u, refreshToken));
        }
        public static async Task<IResult> HandleRefreshToken(RefreshRequestDTO refreshRequestDTO, WorkoutTrackerDb db, TokenService tokenService)
        {
            var refreshTokenHash = tokenService.HashToken(refreshRequestDTO.RefreshToken);
            var existingRefreshToken = await db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == refreshTokenHash);



            if (existingRefreshToken == null || existingRefreshToken.ExpiresAt < DateTime.UtcNow)
            {
                return Results.Unauthorized();
            }
            if (existingRefreshToken.RevokeAt != null)
            {

                await db.RefreshTokens.Where(rt => rt.FamilyId == existingRefreshToken.FamilyId && rt.RevokeAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(rt => rt.RevokeAt, DateTime.UtcNow));
                return Results.Unauthorized();
            }
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == existingRefreshToken.UserId);
            if (user == null)
            {
                return Results.BadRequest(new { message = "User not found" });
            }
            // Generate new JWT and refresh token
            var newJwtToken = tokenService.GenerateToken(user);
            var newRefreshToken = tokenService.GenerateRefreshToken();
            var newRefreshTokenHash = tokenService.HashToken(newRefreshToken);
            // Update the existing refresh token
            existingRefreshToken.RevokeAt = DateTime.UtcNow;
            existingRefreshToken.ReplacedByTokenHash = newRefreshTokenHash;
            // Add the new refresh token to the database
            var newRefreshTokenEntity = new RefreshTokens
            {
                Id = 0,
                TokenHash = newRefreshTokenHash,
                UserId = user.Id,
                FamilyId = existingRefreshToken.FamilyId,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                RevokeAt = null,
                ReplacedByTokenHash = null
            };
            db.RefreshTokens.Add(newRefreshTokenEntity);
            await db.SaveChangesAsync();
            var userDto = new UserDTO(user.Id, user.Name, user.Email);
            return Results.Ok(new AuthResponseDTO(newJwtToken, userDto, newRefreshToken));
        }
    }
}
