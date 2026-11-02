using Microsoft.IdentityModel.Tokens;
using System.Text;
using Workout_Tracker.Models;
using Workout_Tracker.Options;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace Workout_Tracker.Services
{
    public class TokenService
    {
        private readonly JwtOptions _options;
        public TokenService(JwtOptions options)
        {
            _options = options;
        }
        public string GenerateToken(Users user)
        {
            var byteKey = Encoding.UTF8.GetBytes(_options.Key);
            var symmetricKey = new SymmetricSecurityKey(byteKey);
            var signingCredentials = new SigningCredentials(symmetricKey, SecurityAlgorithms.HmacSha256Signature);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Email, user.Email)
                ]),
                Expires = DateTime.UtcNow.AddHours(2),
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                SigningCredentials = signingCredentials

            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
