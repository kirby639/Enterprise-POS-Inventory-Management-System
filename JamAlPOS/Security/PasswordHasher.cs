using System.Security.Cryptography;
using System.Text;

namespace JamAlPOS.Security
{
    public static class PasswordHasher
    {
        /// <summary>
        /// Matches SQL seed exactly:
        /// CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', @salt + @password), 2)
        /// </summary>
        public static string Hash(string salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + password));
                var sb = new StringBuilder(64);
                foreach (var b in hash) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        public static string NewSalt()
        {
            var buf = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(buf);
            var sb = new StringBuilder(32);
            foreach (var b in buf) sb.Append(b.ToString("X2"));
            return sb.ToString();
        }
    }
}