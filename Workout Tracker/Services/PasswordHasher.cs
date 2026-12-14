using Konscious.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;

namespace Workout_Tracker.Services
{
    public class PasswordHasher
    {
        public string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var h = new Argon2id(Encoding.UTF8.GetBytes(password))
            {
                Salt = salt,
                DegreeOfParallelism = 1,
                MemorySize = 19456,
                Iterations = 2
            };
            var hash = h.GetBytes(32);
            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }
        public bool Verify(string password, string hashedPassword)
        {
            var parts = hashedPassword.Split('.');
            if (parts.Length != 2)
            {
                return false;
            }
            var salt = Convert.FromBase64String(parts[0]);
            var hash = Convert.FromBase64String(parts[1]);
            var h = new Argon2id(Encoding.UTF8.GetBytes(password))
            {
                Salt = salt,
                DegreeOfParallelism = 1,
                MemorySize = 19456,
                Iterations = 2
            };
            var computedHash = h.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(computedHash, hash);
        }
    }
}
