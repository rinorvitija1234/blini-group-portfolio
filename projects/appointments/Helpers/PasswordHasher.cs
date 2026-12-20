using System.Security.Cryptography;
using System.Text;

namespace HospitalManagementSystem.Helpers
{
    public static class PasswordHasher
    {
        private const string Salt = "HospitalManagementSystem|";

        public static string Hash(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Salt + (password ?? string.Empty));
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder(hash.Length * 2);

                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }
    }
}
