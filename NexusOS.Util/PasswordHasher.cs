using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;

namespace NexusOS.Util
{
    public class PasswordHasher
    {
        // Theo khuyến nghị OWASP cho PBKDF2-HMAC-SHA256
        private const int IterationCount = 600_000;

        private const string HashVersionPrefix = "v2";

        // Kích thước của salt để tăng độ ngẫu nhiên
        private const int SaltSize = 128 / 8;

        // Kích thước của hash output
        private const int HashSize = 256 / 8;

        public static string HashPassword(string password)
        {
            // Tạo một salt ngẫu nhiên an toàn
            byte[] salt = new byte[SaltSize];
            RandomNumberGenerator.Fill(salt);

            // Hash mật khẩu với salt sử dụng PBKDF2
            byte[] hashBytes = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: IterationCount,
                numBytesRequested: HashSize
            );

            return $"{HashVersionPrefix}${IterationCount}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hashBytes)}";
        }

        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(hashedPassword))
                return false;

            // Kiểm tra tiền tố phiên bản hash (vd: "v1$"), so sánh chính xác từng ký tự (Ordinal)
            if (!hashedPassword.StartsWith($"{HashVersionPrefix}$", StringComparison.Ordinal))
                return false;

            // Tách chuỗi theo dấu '$' — định dạng hợp lệ phải có đúng 4 phần: [version, iterations, salt, hash]
            var parts = hashedPassword.Split('$');
            if (parts.Length != 4)
                return false;

            // Parse số vòng lặp băm (iterations) và đảm bảo là số nguyên dương
            if (!int.TryParse(parts[1], out int iterations) || iterations <= 0)
                return false;

            //  Giải mã Base64 của salt và kiểm tra độ dài byte khớp với SaltSize chuẩn
            if (!TryFromBase64String(parts[2], out byte[] salt) || salt.Length != SaltSize)
                return false;

            // Giải mã Base64 của mật khẩu đã băm và kiểm tra độ dài byte khớp với HashSize chuẩn
            if (!TryFromBase64String(parts[3], out byte[] storedHash) || storedHash.Length != HashSize)
                return false;

            byte[] hashBytes = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: iterations,
                numBytesRequested: HashSize
            );

            return CryptographicOperations.FixedTimeEquals(hashBytes, storedHash);
        }

        private static bool TryFromBase64String(string input, out byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                bytes = Array.Empty<byte>();
                return false;
            }

            // Ước lượng kích thước tối đa sau giải mã Base64 và cộng dư 3 byte cho an toàn
            Span<byte> buffer = new byte[(input.Length * 3) / 4 + 3];

            // Giải mã Base64 an toàn vào buffer tạm rồi cắt đúng số byte
            if (Convert.TryFromBase64String(input, buffer, out int bytesWritten))
            {
                bytes = buffer[..bytesWritten].ToArray();
                return true;
            }

            bytes = Array.Empty<byte>();
            return false;
        }
    }
}
