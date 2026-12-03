using System;
using System.Security.Cryptography;

namespace InventoryManager.Common
{
    public static class PasswordHelper
    {
        public static string CreateSalt()
        {
            byte[] bytes = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes);
        }

        public static string Hash(string password, string salt)
        {
            byte[] pwd = System.Text.Encoding.UTF8.GetBytes(password ?? string.Empty);
            byte[] slt = Convert.FromBase64String(salt);
            using (Rfc2898DeriveBytes derive = new Rfc2898DeriveBytes(pwd, slt, 10000))
            {
                return Convert.ToBase64String(derive.GetBytes(32));
            }
        }

        public static bool Verify(string password, string salt, string hash)
        {
            return string.Equals(Hash(password, salt), hash, StringComparison.Ordinal);
        }
    }
}
