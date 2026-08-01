using System;
using System.Security.Cryptography;
using System.Text;

namespace GarageMS.Common.Security
{
    /// <summary>
    /// BcryptHasher - Bọc thư viện BCrypt.Net-Next để hash/kiểm tra mật khẩu.
    /// Sử dụng BCrypt giúp mật khẩu lưu trữ an toàn (salt tự động, chậm hơn MD5/SHA).
    /// </summary>
    public static class BcryptHasher
    {
        private const int WorkFactor = 11;

        /// <summary>
        /// Hash mật khẩu với BCrypt.
        /// </summary>
        public static string Hash(string plainPassword)
        {
            if (string.IsNullOrWhiteSpace(plainPassword))
                throw new ArgumentException("Mật khẩu không được để trống.");
            return BCrypt.Net.BCrypt.HashPassword(plainPassword, WorkFactor);
        }

        /// <summary>
        /// Kiểm tra mật khẩu khớp với hash đã lưu.
        /// </summary>
        public static bool Verify(string plainPassword, string hashedPassword)
        {
            if (string.IsNullOrWhiteSpace(plainPassword) || string.IsNullOrWhiteSpace(hashedPassword))
                return false;
            try
            {
                return BCrypt.Net.BCrypt.Verify(plainPassword, hashedPassword);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra độ mạnh mật khẩu theo chính sách (>=8 ký tự, có chữ hoa, thường, số, ký tự đặc biệt).
        /// </summary>
        public static bool IsStrongPassword(string password, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(password) || password.Length < 8)
            {
                error = "Mật khẩu phải có ít nhất 8 ký tự.";
                return false;
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[A-Z]"))
            {
                error = "Mật khẩu phải chứa ít nhất 1 chữ hoa.";
                return false;
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[a-z]"))
            {
                error = "Mật khẩu phải chứa ít nhất 1 chữ thường.";
                return false;
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[0-9]"))
            {
                error = "Mật khẩu phải chứa ít nhất 1 chữ số.";
                return false;
            }
            if (!System.Text.RegularExpressions.Regex.IsMatch(password, "[^a-zA-Z0-9]"))
            {
                error = "Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt.";
                return false;
            }
            return true;
        }

        /// <summary>
        /// Tạo mật khẩu ngẫu nhiên an toàn.
        /// </summary>
        public static string GenerateRandomPassword(int length = 10)
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnpqrstuvwxyz";
            const string digits = "23456789";
            const string special = "!@#$%*";

            var rng = new RNGCryptoServiceProvider();
            var pool = upper + lower + digits + special;
            var sb = new StringBuilder();

            // Đảm bảo ít nhất 1 loại mỗi ký tự
            sb.Append(RandomChar(rng, upper));
            sb.Append(RandomChar(rng, lower));
            sb.Append(RandomChar(rng, digits));
            sb.Append(RandomChar(rng, special));

            for (int i = sb.Length; i < length; i++)
                sb.Append(RandomChar(rng, pool));

            // Xáo trộn
            var arr = sb.ToString().ToCharArray();
            for (int i = arr.Length - 1; i > 0; i--)
            {
                var j = Next(rng, i + 1);
                var tmp = arr[i]; arr[i] = arr[j]; arr[j] = tmp;
            }
            return new string(arr);
        }

        private static char RandomChar(RNGCryptoServiceProvider rng, string pool)
        {
            return pool[Next(rng, pool.Length)];
        }

        private static int Next(RNGCryptoServiceProvider rng, int maxExclusive)
        {
            var buffer = new byte[4];
            rng.GetBytes(buffer);
            uint val = BitConverter.ToUInt32(buffer, 0);
            return (int)(val % (uint)maxExclusive);
        }
    }

    /// <summary>
    /// OtpGenerator - Sinh mã OTP số 6 chữ số.
    /// </summary>
    public static class OtpGenerator
    {
        public static string Generate(int length = 6)
        {
            var rng = new RNGCryptoServiceProvider();
            var sb = new StringBuilder();
            for (int i = 0; i < length; i++)
            {
                var buffer = new byte[4];
                rng.GetBytes(buffer);
                sb.Append((char)('0' + (BitConverter.ToUInt32(buffer, 0) % 10)));
            }
            return sb.ToString();
        }
    }
}
