using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;
using StackExchange.Redis;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NexusOS.BLL.Services
{
    public class AccountService : IAccountService
    {
        #region Infrastructure

        private static readonly TimeSpan OtpTtl = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan OtpVerifiedTtl = TimeSpan.FromMinutes(5);
        private static readonly object _memoryOtpLock = new(); // Đồng bộ khóa khi fallback sang IMemoryCache

        private readonly NexusOsContext _context; // Dùng để truy cập vào DbContext
        private readonly IConfiguration _config; // Dùng để đọc cấu hình ứng dụng
        private readonly IdentityOptions _options; // Dùng để lấy thiết lập Identity
        private readonly IStringLocalizer<SharedResource> _localizer; // Dùng để đa ngôn ngữ hóa thông báo
        private readonly MailHelpers _mailHelpers; // Dùng để quản lý việc gửi email
        private readonly ICurrentUserService _currentUser; // Dùng để lấy thông tin người dùng hiện tại
        private readonly IPermissionService _permissionService; // Dùng để lấy danh sách quyền của người dùng
        private readonly IConnectionMultiplexer? _redis; // Lưu trữ OTP phân tán trên Redis kèm TTL
        private readonly IMemoryCache _memoryCache; // Fallback lưu OTP trên RAM kèm TTL khi Redis chưa chạy

        public AccountService(NexusOsContext context, IConfiguration config,
            IStringLocalizer<SharedResource> localizer, IOptions<IdentityOptions> options, MailHelpers mailHelpers,
            ICurrentUserService currentUser, IPermissionService permissionService,
            IMemoryCache memoryCache, IConnectionMultiplexer? redis = null)
        {
            _context = context;
            _config = config;
            _localizer = localizer;
            _options = options.Value;
            _mailHelpers = mailHelpers;
            _currentUser = currentUser;
            _permissionService = permissionService;
            _memoryCache = memoryCache;
            _redis = redis;
        }

        #endregion

        #region Default Operations

        #endregion

        #region Custom Operations

        public async Task<APIResults<string>> Auth(UserModel request)
        {
            var username = DataHelpers.GetString(request.Username);
            var password = DataHelpers.GetString(request.Password);

            var user = await _context.Users
                .FirstOrDefaultAsync(s => s.IsDelete != true && s.UserStatus == UserStatus.Active.ToString()
                    && !string.IsNullOrWhiteSpace(s.Username) && (s.Username == username || s.Email == username));

            #region Verify user credentials and lockout

            if (user == null)
                return APIResults<string>.Failure(_localizer[Messages.InvalidUsernameOrPassword]); // Luôn trả ra message chung chung để tránh hacker biết được thông tin chính xác

            if (user.LockoutEnd.HasValue)
            {
                if (user.LockoutEnd.Value > DateTime.UtcNow)
                {
                    var remainingMinutes = (int)Math.Ceiling((user.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes);
                    return APIResults<string>.Failure(_localizer[Messages.AccountLockedWithTime, remainingMinutes]);
                }

                user.LockoutEnd = null;
                user.FailedLoginCount = 0;
            }

            var isUserModified = _context.Entry(user).State == EntityState.Modified; // Kiểm tra xem entity có bị thay đổi kể từ lúc lấy từ DB lên

            var checkPassword = PasswordHasher.VerifyPassword(password, DataHelpers.GetString(user.PasswordHash));
            if (checkPassword == false)
            {
                user.FailedLoginCount = (user.FailedLoginCount ?? 0) + 1;

                if (user.FailedLoginCount >= 5)
                {
                    user.LockoutEnd = DateTime.UtcNow.AddMinutes(10);
                    await _context.SaveChangesAsync();

                    return APIResults<string>.Failure(_localizer[Messages.AccountLockedWithTime, 10]);
                }

                await _context.SaveChangesAsync();

                return APIResults<string>.Failure(_localizer[Messages.InvalidUsernameOrPassword]); // Luôn trả ra message chung chung để tránh hacker biết được thông tin chính xác
            }
            else if (user.FailedLoginCount > 0 || user.LockoutEnd.HasValue || isUserModified)
            {
                user.FailedLoginCount = 0;
                user.LockoutEnd = null;
                await _context.SaveChangesAsync();
            }

            #endregion

            var employee = await _context.Employees.FirstOrDefaultAsync(s => s.IsDelete != true
                && s.Id == DataHelpers.GetGuid(user.EmployeeId));

            var id = employee != null ? employee.Id : Guid.Empty;
            var employeeName = employee != null ? employee.EmployeeName : string.Empty;
            var gender = employee != null ? employee.Gender : string.Empty;
            var photo = employee != null ? employee.Photo : string.Empty;

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString()),
                new Claim(ClaimTypes.Name, DataHelpers.GetString(user.Username)),
                new Claim(ClaimTypes.GivenName, DataHelpers.GetString(employeeName)),
                new Claim(ClaimTypes.Gender, DataHelpers.GetString(gender)),
                new Claim("Avatar", DataHelpers.GetString(photo)),
                new Claim("UserID", DataHelpers.GetString(user.Id.ToString())),
                new Claim("OwnerID", DataHelpers.GetString(id.ToString())),
            };

            #region Add roleIds to claim Role

            var roleIds = await _context.UserRoles
                .AsNoTracking()
                .Where(s => s.IsDelete != true && s.IsActive != false && s.UserId == user.Id)
                .Select(s => s.RoleId)
                .ToListAsync();

            claims.AddRange(roleIds.Select(roleId => new Claim(ClaimTypes.Role, DataHelpers.GetString(roleId))));

            #endregion

            var tokenKey = _config["Tokens:Key"];
            var tokenIssuer = _config["Tokens:Issuer"];

            if (string.IsNullOrEmpty(tokenKey))
                return APIResults<string>.Failure(_localizer[Messages.TokenKeyNotConfigured]);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            DateTime expirationTime = request.Remember
                ? DateTime.UtcNow.AddMonths(1)
                : DateTime.UtcNow.Add(await GetSessionTimeoutAsync()); // UtcNow để không lỗi khi server khác timezone

            var token = new JwtSecurityToken(tokenIssuer, tokenIssuer, claims,
               expires: expirationTime, signingCredentials: creds);

            return token != null
                ? APIResults<string>.Success(new JwtSecurityTokenHandler().WriteToken(token), _localizer[Messages.AuthSuccess])
                : APIResults<string>.Failure(_localizer[Messages.AuthFailure]);
        }

        public async Task<APIResults<bool>> ResetPass(UserModel request)
        {
            var mail = DataHelpers.GetString(request.Email).Trim().ToLowerInvariant();
            var password = DataHelpers.GetString(request.Password);
            var otpKey = $"{AppConstants.OtpKeyPrefix}{mail}";

            if (!await IsOtpVerifiedAsync(otpKey))
                return APIResults<bool>.Failure(_localizer[Messages.OTPNotFound]);

            var validationResult = ValidatePass(password);
            if (validationResult.Any())
            {
                var error = string.Join(", ", validationResult.Select(e =>
                    e.Description != null && e.Description.Length > 0
                    ? $"{e.Code}|{string.Join("|", e.Description)}" : e.Code));

                return APIResults<bool>.Failure(error);
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(s => s.IsDelete != true && s.Email == mail);

            if (user == null)
                return APIResults<bool>.Failure(_localizer[Messages.NotFoundUpdate]);

            user.PasswordHash = PasswordHasher.HashPassword(password);

            var result = await _context.SaveChangesAsync();

            if (result > 0)
            {
                await RemoveOtpAsync(otpKey);
                return APIResults<bool>.Success(true, _localizer[Messages.ResetPasswordSuccess]);
            }

            return APIResults<bool>.Failure(_localizer[Messages.ResetPasswordFailure]);
        }

        public List<IdentityError> ValidatePass(string password)
        {
            var errors = new List<IdentityError>();

            if (password.Length < _options.Password.RequiredLength)
                errors.Add(new IdentityError
                {
                    Code = _localizer[Messages.RequiredLength],
                    Description = _options.Password.RequiredLength.ToString()
                });

            if (_options.Password.RequireDigit && !password.Any(char.IsDigit))
                errors.Add(new IdentityError { Code = _localizer[Messages.RequireDigit] });

            if (_options.Password.RequireLowercase && !password.Any(char.IsLower))
                errors.Add(new IdentityError { Code = _localizer[Messages.RequireLowercase] });

            if (_options.Password.RequireUppercase && !password.Any(char.IsUpper))
                errors.Add(new IdentityError { Code = _localizer[Messages.RequireUppercase] });

            if (_options.Password.RequireNonAlphanumeric && password.All(char.IsLetterOrDigit))
                errors.Add(new IdentityError { Code = _localizer[Messages.RequireNonAlphanumeric] });

            if (password.Distinct().Count() < _options.Password.RequiredUniqueChars)
                errors.Add(new IdentityError
                {
                    Code = _localizer[Messages.RequiredUniqueChars],
                    Description = _options.Password.RequiredUniqueChars.ToString()
                });

            return errors;
        }

        private async Task<bool> IsOtpVerifiedAsync(string otpKey)
        {
            if (_redis is { IsConnected: true })
            {
                try
                {
                    var db = _redis.GetDatabase();
                    var isVerifiedVal = await db.HashGetAsync(otpKey, AppConstants.OtpFieldIsVerified);
                    return isVerifiedVal.HasValue && isVerifiedVal == 1;
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    // Fallback sang IMemoryCache bên dưới khi Redis gặp sự cố
                }
            }

            lock (_memoryOtpLock)
            {
                if (!_memoryCache.TryGetValue<OtpEntry>(otpKey, out var entry) || entry == null || !entry.IsVerified)
                    return false;

                if (DateTime.UtcNow > entry.ExpiresAt)
                {
                    _memoryCache.Remove(otpKey);
                    return false;
                }

                return true;
            }
        }

        private async Task RemoveOtpAsync(string otpKey)
        {
            if (_redis is { IsConnected: true })
            {
                try
                {
                    await _redis.GetDatabase().KeyDeleteAsync(otpKey);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    // Bỏ qua lỗi xóa khi Redis mất kết nối
                }
            }

            lock (_memoryOtpLock)
            {
                _memoryCache.Remove(otpKey);
            }
        }

        public async Task<APIResults<UserAccessModel>> GetMyAccess()
        {
            var userId = _currentUser.UserId;
            if (userId == Guid.Empty)
                return APIResults<UserAccessModel>.Failure(_localizer[Messages.NotFoundGet]);

            var roleNames = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                where ur.UserId == userId
                    && ur.IsDelete != true
                    && ur.IsActive != false
                    && r.IsDelete != true
                    && r.IsActive != false
                    && !string.IsNullOrWhiteSpace(r.RoleName)
                select r.RoleName!)
                .Distinct()
                .ToListAsync();

            var permissions = await _permissionService.GetUserPermissions(userId);

            var result = new UserAccessModel
            {
                RoleName = roleNames.Count > 0 ? string.Join(", ", roleNames) : null,
                Permissions = permissions.ToList()
            };

            return APIResults<UserAccessModel>.Success(result, _localizer[Messages.GetResultSuccess]);
        }

        #region Otp

        #region SendOtp

        public async Task<APIResults<bool>> SendOTP(MailModel mail)
        {
            var email = DataHelpers.GetString(mail.To).Trim().ToLowerInvariant();

            var user = await _context.Users
                .FirstOrDefaultAsync(s => s.IsDelete != true && s.Email == email);

            if (user == null)
                return APIResults<bool>.Failure(_localizer[Messages.MailNotFound]);

            var otpString = await GenerateOtpAsync(email);
            var otpMail = new MailModel
            {
                To = email,
                Subject = "SendOTP",
                Body = otpString
            };

            var result = await _mailHelpers.SendMail(otpMail);

            return result
                ? APIResults<bool>.Success(true, _localizer[Messages.SendMailSuccess])
                : APIResults<bool>.Failure(_localizer[Messages.SendMailFailure]);
        }

        private async Task<string> GenerateOtpAsync(string email)
        {
            // Sinh OTP 6 chữ số an toàn (không bị lệch modulo)
            var otp = RandomNumberGenerator.GetInt32(0, 1_000_000);
            var otpString = otp.ToString("D6");

            // Tạo salt + hash OTP
            var salt = Guid.CreateVersion7().ToString();
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(otpString + salt));
            var hashed = Convert.ToBase64String(hashBytes);

            // Ưu tiên lưu vào Redis Hash kèm TTL tự động hủy; fallback sang IMemoryCache nếu Redis chưa chạy
            var otpKey = $"{AppConstants.OtpKeyPrefix}{email}";
            if (_redis is { IsConnected: true })
            {
                try
                {
                    var db = _redis.GetDatabase();
                    await db.KeyDeleteAsync(otpKey);
                    await db.HashSetAsync(otpKey, new HashEntry[]
                    {
                        new(AppConstants.OtpFieldHashed, hashed),
                        new(AppConstants.OtpFieldSalt, salt),
                        new(AppConstants.OtpFieldAttemptsLeft, 3),
                        new(AppConstants.OtpFieldIsVerified, 0)
                    });
                    await db.KeyExpireAsync(otpKey, OtpTtl);

                    return otpString;
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    // Fallback sang IMemoryCache bên dưới khi Redis gặp sự cố
                }
            }

            lock (_memoryOtpLock)
            {
                _memoryCache.Set(otpKey, new OtpEntry
                {
                    Hashed = hashed,
                    Salt = salt,
                    ExpiresAt = DateTime.UtcNow.Add(OtpTtl),
                    AttemptsLeft = 3,
                    IsVerified = false
                }, OtpTtl);
            }

            return otpString;
        }

        #endregion

        #region ValidateOtp

        public async Task<APIResults<bool>> ValidateOtp(OTPModel request)
        {
            var mail = DataHelpers.GetString(request.Email).Trim().ToLowerInvariant();
            var otp = DataHelpers.GetString(request.Otp);

            var validateMessage = await ValidateOtpAsync(mail, otp);
            if (!string.IsNullOrEmpty(validateMessage))
                return APIResults<bool>.Failure(validateMessage);

            return APIResults<bool>.Success(true, _localizer[Messages.OTPCorrect]);
        }

        private async Task<string> ValidateOtpAsync(string email, string otp)
        {
            var otpKey = $"{AppConstants.OtpKeyPrefix}{email}";

            if (_redis is { IsConnected: true })
            {
                try
                {
                    return await ValidateOtpFromRedis(otpKey, otp);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    // Fallback sang IMemoryCache bên dưới khi Redis gặp sự cố
                }
            }

            return ValidateOtpFromMemory(otpKey, otp);
        }

        private async Task<string> ValidateOtpFromRedis(string otpKey, string otp)
        {
            var db = _redis!.GetDatabase();
            var entries = await db.HashGetAllAsync(otpKey);

            if (entries.Length == 0)
                return _localizer[Messages.OTPNotFound];

            var map = entries.ToDictionary(e => e.Name.ToString(), e => e.Value);
            var isVerified = map.TryGetValue(AppConstants.OtpFieldIsVerified, out var verifiedVal) && verifiedVal == 1;
            if (isVerified)
                return _localizer[Messages.OTPNotFound];

            var attemptsLeft = map.TryGetValue(AppConstants.OtpFieldAttemptsLeft, out var attemptsVal) && attemptsVal.TryParse(out long parsedAttempts)
                ? parsedAttempts : 0;

            if (attemptsLeft <= 0)
            {
                await db.KeyDeleteAsync(otpKey);
                return _localizer[Messages.OTPNoAttemptsLeft];
            }

            var storedHashed = map.TryGetValue(AppConstants.OtpFieldHashed, out var hashedVal) ? hashedVal.ToString() : string.Empty;
            var salt = map.TryGetValue(AppConstants.OtpFieldSalt, out var saltVal) ? saltVal.ToString() : string.Empty;

            if (!TryFromBase64String(storedHashed, out var storedHashBytes))
            {
                await db.KeyDeleteAsync(otpKey);
                return _localizer[Messages.OTPNotFound];
            }

            // Hash OTP nhập vào và so sánh hằng thời gian (chống Timing Attack)
            var hashInput = SHA256.HashData(Encoding.UTF8.GetBytes(otp + salt));

            // So sánh 2 mảng byte hash trong thời gian cố định (constant-time) để chống Timing Attack.
            if (!CryptographicOperations.FixedTimeEquals(hashInput, storedHashBytes))
            {
                // Giảm nguyên tử trên Redis để tránh Race Condition khi có nhiều request đồng thời
                var remaining = await db.HashDecrementAsync(otpKey, AppConstants.OtpFieldAttemptsLeft, 1);
                if (remaining <= 0)
                {
                    await db.KeyDeleteAsync(otpKey);
                    return _localizer[Messages.OTPNoAttemptsLeft];
                }

                return _localizer[Messages.OTPIncorrect, remaining];
            }

            // OTP đúng → đánh dấu đã xác thực và đặt lại TTL 5 phút để đổi mật khẩu
            await db.HashSetAsync(otpKey, AppConstants.OtpFieldIsVerified, 1);
            await db.KeyExpireAsync(otpKey, OtpVerifiedTtl);

            return string.Empty;
        }

        private string ValidateOtpFromMemory(string otpKey, string otp)
        {
            lock (_memoryOtpLock)
            {
                if (!_memoryCache.TryGetValue<OtpEntry>(otpKey, out var entry) || entry == null || entry.IsVerified)
                    return _localizer[Messages.OTPNotFound];

                if (DateTime.UtcNow > entry.ExpiresAt)
                {
                    _memoryCache.Remove(otpKey);
                    return _localizer[Messages.OTPExpired];
                }

                if (entry.AttemptsLeft <= 0)
                {
                    _memoryCache.Remove(otpKey);
                    return _localizer[Messages.OTPNoAttemptsLeft];
                }

                if (!TryFromBase64String(entry.Hashed, out var storedHashBytes))
                {
                    _memoryCache.Remove(otpKey);
                    return _localizer[Messages.OTPNotFound];
                }

                var hashInput = SHA256.HashData(Encoding.UTF8.GetBytes(otp + entry.Salt));

                if (!CryptographicOperations.FixedTimeEquals(hashInput, storedHashBytes))
                {
                    entry.AttemptsLeft--;
                    if (entry.AttemptsLeft <= 0)
                    {
                        _memoryCache.Remove(otpKey);
                        return _localizer[Messages.OTPNoAttemptsLeft];
                    }

                    return _localizer[Messages.OTPIncorrect, entry.AttemptsLeft];
                }

                entry.IsVerified = true;
                entry.ExpiresAt = DateTime.UtcNow.Add(OtpVerifiedTtl);
                _memoryCache.Set(otpKey, entry, OtpVerifiedTtl);

                return string.Empty;
            }
        }

        private static bool TryFromBase64String(string input, out byte[] bytes)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                bytes = Array.Empty<byte>();
                return false;
            }

            Span<byte> buffer = new byte[(input.Length * 3) / 4 + 3];
            if (Convert.TryFromBase64String(input, buffer, out int bytesWritten))
            {
                bytes = buffer[..bytesWritten].ToArray();
                return true;
            }

            bytes = Array.Empty<byte>();
            return false;
        }

        private async Task<TimeSpan> GetSessionTimeoutAsync()
        {
            var settingValue = await _context.SystemSettings
                .AsNoTracking()
                .Where(s => s.IsDelete != true && s.SettingKey == AppConstants.SessionTimeout)
                .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
                .Select(s => s.SettingValue)
                .FirstOrDefaultAsync();

            return ParseSessionTimeout(settingValue);
        }

        private static TimeSpan ParseSessionTimeout(string? value)
        {
            var defaultTimeout = TimeSpan.FromMinutes(30);
            if (string.IsNullOrWhiteSpace(value))
                return defaultTimeout;

            var parts = value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0
                || !double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var amount)
                || amount <= 0)
                return defaultTimeout;

            var unit = parts.Length > 1 ? parts[1].ToLowerInvariant() : "min";
            if (unit.StartsWith("hour") || unit.StartsWith("hr") || unit == "h")
                return TimeSpan.FromHours(amount);
            if (unit.StartsWith("day") || unit == "d")
                return TimeSpan.FromDays(amount);
            if (unit.StartsWith("min") || unit == "m")
                return TimeSpan.FromMinutes(amount);

            return defaultTimeout;
        }

        #endregion

        #endregion

        #endregion
    }
}
