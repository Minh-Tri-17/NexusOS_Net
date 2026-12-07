using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;
using StackExchange.Redis;

namespace NexusOS.BLL.Services
{
    public class SystemSettingService : ISystemSettingService
    {
        #region Infrastructure

        private const string VersionKey = "system_setting:version";
        private readonly NexusOsContext _context;
        private readonly ICurrentUserService _currentUser;
        private readonly DbSet<SystemSetting> _dbSet;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly IRedisCacheService _cache;
        private readonly CacheHelpers _cacheHelper;
        private readonly IConnectionMultiplexer _redisConnection;
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _hostEnvironment;

        private static readonly IReadOnlyList<SystemSettingBatchItemModel> DefaultSettings =
        [
            // General
            new() { SettingGroup = "General", SettingKey = "MaintenanceMode", SettingValue = "false", ValueType = "Boolean", SystemSettingName = "Maintenance Mode" },
            new() { SettingGroup = "General", SettingKey = "SelfServicePortal", SettingValue = "true", ValueType = "Boolean", SystemSettingName = "Self-Service Portal" },
            new() { SettingGroup = "General", SettingKey = "PayrollLock", SettingValue = "true", ValueType = "Boolean", SystemSettingName = "Payroll Lock" },
            new() { SettingGroup = "General", SettingKey = "AutoBackups", SettingValue = "true", ValueType = "Boolean", SystemSettingName = "Auto Backups" },
            new() { SettingGroup = "General", SettingKey = "DateFormat", SettingValue = "MMM DD, YYYY (May 20, 2026)", ValueType = "String", SystemSettingName = "Date Display Format" },
            new() { SettingGroup = "General", SettingKey = "WorkWeek", SettingValue = "Monday - Friday (5 Days)", ValueType = "String", SystemSettingName = "Standard Work Week" },

            // Organization
            new() { SettingGroup = "Organization", SettingKey = "OrgLogoUrl", SettingValue = "", ValueType = "String", SystemSettingName = "Organization Logo URL" },
            new() { SettingGroup = "Organization", SettingKey = "OrgName", SettingValue = "NexusOS Corporation", ValueType = "String", SystemSettingName = "Organization Name" },
            new() { SettingGroup = "Organization", SettingKey = "IndustrySector", SettingValue = "Technology & Software", ValueType = "String", SystemSettingName = "Industry Sector" },
            new() { SettingGroup = "Organization", SettingKey = "CompanySize", SettingValue = "500 - 1,000 employees", ValueType = "String", SystemSettingName = "Company Size" },
            new() { SettingGroup = "Organization", SettingKey = "Timezone", SettingValue = "(GMT+07:00) Bangkok, Hanoi, Jakarta", ValueType = "String", SystemSettingName = "Timezone" },
            new() { SettingGroup = "Organization", SettingKey = "BaseCurrency", SettingValue = "VND (₫) - Vietnamese Dong", ValueType = "String", SystemSettingName = "Base Currency" },
            new() { SettingGroup = "Organization", SettingKey = "DefaultLanguage", SettingValue = "Vietnamese (Tiếng Việt)", ValueType = "String", SystemSettingName = "Default Language" },

            // Security
            new() { SettingGroup = "Security", SettingKey = "Require2FA", SettingValue = "true", ValueType = "Boolean", SystemSettingName = "Multi-Factor Auth (2FA)" },
            new() { SettingGroup = "Security", SettingKey = "SessionTimeout", SettingValue = "30 mins", ValueType = "String", SystemSettingName = "Session Timeout" },

            // Notifications
            new() { SettingGroup = "Notifications", SettingKey = "EmailNotifications", SettingValue = "true", ValueType = "Boolean", SystemSettingName = "Email Notifications" },
            new() { SettingGroup = "Notifications", SettingKey = "PushNotifications", SettingValue = "true", ValueType = "Boolean", SystemSettingName = "Push Notifications" },
            new() { SettingGroup = "Notifications", SettingKey = "SmsBroadcasts", SettingValue = "false", ValueType = "Boolean", SystemSettingName = "SMS Broadcasts" }
        ];

        public SystemSettingService(NexusOsContext context,ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer,IRedisCacheService cache, CacheHelpers cacheHelper,
            IConnectionMultiplexer redisConnection,IConfiguration configuration,IHostEnvironment hostEnvironment)
        {
            _context = context;
            _currentUser = currentUser;
            _localizer = localizer;
            _dbSet = _context.Set<SystemSetting>();
            _cache = cache;
            _cacheHelper = cacheHelper;
            _redisConnection = redisConnection;
            _configuration = configuration;
            _hostEnvironment = hostEnvironment;
        }

        #endregion

        #region Custom Operations

        public async Task<APIResults<List<SystemSettingModel>>> GetAllSettings(string? group = null)
        {
            var normalizedGroup = string.IsNullOrWhiteSpace(group) ? "all" : group.Trim().ToLowerInvariant();

            if (!_cacheHelper.IsCacheDisabled)
            {
                try
                {
                    var version = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    var cacheKey = $"system_setting:list:{version}:{normalizedGroup}";

                    var cached = await _cache.GetAsync<List<SystemSettingModel>>(cacheKey);
                    if (cached is not null)
                        return APIResults<List<SystemSettingModel>>.Success(cached, _localizer[Messages.GetListResultSuccess]);

                    var items = await QuerySettingsByGroupAsync(group);

                    var currentVersion = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    if (version == currentVersion)
                        await _cache.SetAsync(cacheKey, items, TimeSpan.FromMinutes(5));

                    return APIResults<List<SystemSettingModel>>.Success(items, _localizer[Messages.GetListResultSuccess]);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    _cacheHelper.DisableCache();
                }
            }

            var fallbackItems = await QuerySettingsByGroupAsync(group);
            return APIResults<List<SystemSettingModel>>.Success(fallbackItems, _localizer[Messages.GetListResultSuccess]);
        }

        public async Task<APIResults<SystemSettingModel>> GetLatestSetting(string settingKey)
        {
            if (string.IsNullOrWhiteSpace(settingKey))
                return APIResults<SystemSettingModel>.Failure(_localizer[Messages.NotFoundGet]);

            var trimmedKey = settingKey.Trim();

            if (!_cacheHelper.IsCacheDisabled)
            {
                try
                {
                    var version = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    var cacheKey = $"system_setting:latest:{version}:{trimmedKey.ToLowerInvariant()}";

                    var cached = await _cache.GetAsync<SystemSettingModel>(cacheKey);
                    if (cached is not null)
                        return APIResults<SystemSettingModel>.Success(cached, _localizer[Messages.GetResultSuccess]);

                    var item = await QueryLatestSettingByKeyAsync(trimmedKey);
                    if (item is null)
                        return APIResults<SystemSettingModel>.Failure(_localizer[Messages.NotFoundGet]);

                    var currentVersion = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    if (version == currentVersion)
                        await _cache.SetAsync(cacheKey, item, TimeSpan.FromMinutes(5));

                    return APIResults<SystemSettingModel>.Success(item, _localizer[Messages.GetResultSuccess]);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    _cacheHelper.DisableCache();
                }
            }

            var fallbackItem = await QueryLatestSettingByKeyAsync(trimmedKey);
            if (fallbackItem is null)
                return APIResults<SystemSettingModel>.Failure(_localizer[Messages.NotFoundGet]);

            return APIResults<SystemSettingModel>.Success(fallbackItem, _localizer[Messages.GetResultSuccess]);
        }

        public async Task<APIResults<SystemBrandingModel>> GetBranding()
        {
            if (!_cacheHelper.IsCacheDisabled)
            {
                try
                {
                    var version = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    var cacheKey = $"system_setting:branding:{version}";

                    var cached = await _cache.GetAsync<SystemBrandingModel>(cacheKey);
                    if (cached is not null)
                        return APIResults<SystemBrandingModel>.Success(cached, _localizer[Messages.GetResultSuccess]);

                    var branding = await QueryBrandingAsync();

                    var currentVersion = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    if (version == currentVersion)
                        await _cache.SetAsync(cacheKey, branding, TimeSpan.FromMinutes(5));

                    return APIResults<SystemBrandingModel>.Success(branding, _localizer[Messages.GetResultSuccess]);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    _cacheHelper.DisableCache();
                }
            }

            var fallbackBranding = await QueryBrandingAsync();
            return APIResults<SystemBrandingModel>.Success(fallbackBranding, _localizer[Messages.GetResultSuccess]);
        }

        public async Task<APIResults<bool>> SaveBatch(List<SystemSettingBatchItemModel> items)
        {
            if (items == null || items.Count == 0)
                return APIResults<bool>.Failure(_localizer[Messages.UpdateFailure]);

            var validItems = items
                .Where(x => !string.IsNullOrWhiteSpace(x.SettingKey))
                .ToList();

            if (validItems.Count == 0)
                return APIResults<bool>.Failure(_localizer[Messages.UpdateFailure]);

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                var keys = validItems
                    .Select(x => x.SettingKey.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var existingEntities = await _dbSet
                    .Where(s => s.IsDelete != true && s.SettingKey != null && keys.Contains(s.SettingKey))
                    .ToListAsync();

                var existingByKey = existingEntities
                    .GroupBy(s => s.SettingKey!, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        g => g.Key,
                        g => g.OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt).First(),
                        StringComparer.OrdinalIgnoreCase);

                foreach (var item in validItems)
                {
                    var key = item.SettingKey.Trim();
                    var group = string.IsNullOrWhiteSpace(item.SettingGroup) ? "General" : item.SettingGroup.Trim();

                    if (existingByKey.TryGetValue(key, out var entity))
                    {
                        entity.SettingGroup = group;
                        entity.SettingValue = item.SettingValue;
                        if (!string.IsNullOrWhiteSpace(item.ValueType))
                            entity.ValueType = item.ValueType.Trim();
                        if (!string.IsNullOrWhiteSpace(item.SystemSettingName))
                            entity.SystemSettingName = item.SystemSettingName.Trim();
                        if (item.Note is not null)
                            entity.Note = item.Note;
                        entity.IsDelete = false;
                        entity.UpdatedAt = DateTime.UtcNow;
                        entity.UpdatedBy = _currentUser.UserId;
                    }
                    else
                    {
                        var newEntity = new SystemSetting
                        {
                            Id = Guid.CreateVersion7(),
                            SystemSettingCode = key,
                            SystemSettingName = string.IsNullOrWhiteSpace(item.SystemSettingName) ? key : item.SystemSettingName.Trim(),
                            SettingGroup = group,
                            SettingKey = key,
                            SettingValue = item.SettingValue,
                            ValueType = string.IsNullOrWhiteSpace(item.ValueType) ? "String" : item.ValueType.Trim(),
                            Note = item.Note,
                            IsDelete = false,
                            CreatedAt = DateTime.UtcNow,
                            CreatedBy = _currentUser.UserId,
                            UpdatedAt = DateTime.UtcNow,
                            UpdatedBy = _currentUser.UserId
                        };

                        await _dbSet.AddAsync(newEntity);
                        existingByKey[key] = newEntity;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                await _cacheHelper.InvalidateCacheAsync(VersionKey);

                return APIResults<bool>.Success(true, _localizer[Messages.UpdateSuccess]);
            }
            catch
            {
                return APIResults<bool>.Failure(_localizer[Messages.UpdateFailure]);
            }
        }

        public async Task<APIResults<bool>> ResetDefaults()
        {
            try
            {
                var now = DateTime.UtcNow;
                var userId = _currentUser.UserId;

                await _dbSet
                    .Where(s => s.IsDelete != true)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.IsDelete, true)
                        .SetProperty(x => x.UpdatedAt, now)
                        .SetProperty(x => x.UpdatedBy, userId));

                await _cacheHelper.InvalidateCacheAsync(VersionKey);

                return APIResults<bool>.Success(true, _localizer[Messages.UpdateSuccess]);
            }
            catch
            {
                return APIResults<bool>.Failure(_localizer[Messages.UpdateFailure]);
            }
        }

        public async Task<APIResults<SystemHealthModel>> GetSystemHealth()
        {
            var health = new SystemHealthModel
            {
                CheckedAt = DateTime.UtcNow
            };

            // 1. Database check
            try
            {
                health.DatabaseStatus = await _context.Database.CanConnectAsync() ? "Healthy" : "Unhealthy";
            }
            catch
            {
                health.DatabaseStatus = "Unhealthy";
            }

            // 2. Redis check
            try
            {
                health.RedisStatus = _redisConnection.IsConnected ? "Healthy" : "Degraded";
            }
            catch
            {
                health.RedisStatus = "Degraded";
            }

            // 3. SMTP configuration check
            var smtpHost = _configuration["ConfigMail:SMTPHost"];
            var smtpPort = DataHelpers.GetInt(_configuration["ConfigMail:SMTPPort"]);
            var fromEmail = _configuration["ConfigMail:FromEmail"];
            health.SmtpStatus = !string.IsNullOrWhiteSpace(smtpHost) && smtpPort > 0 && !string.IsNullOrWhiteSpace(fromEmail)
                ? "Healthy" : "Not Configured";

            // 4. File Storage check
            try
            {
                var fileStorageSettings = _configuration
                    .GetSection(AppConstants.FileStorageSection)
                    .Get<FileStorageSettings>() ?? new FileStorageSettings();

                var rootFolder = string.IsNullOrWhiteSpace(fileStorageSettings.RootFolder)
                    ? AppConstants.DefaultUploadFolder
                    : fileStorageSettings.RootFolder;

                var uploadRootPath = Path.GetFullPath(Path.Combine(_hostEnvironment.ContentRootPath, rootFolder));
                if (!Directory.Exists(uploadRootPath))
                    Directory.CreateDirectory(uploadRootPath);

                health.FileStorageStatus = Directory.Exists(uploadRootPath) ? "Healthy" : "Unhealthy";
            }
            catch
            {
                health.FileStorageStatus = "Unhealthy";
            }

            // Overall status
            if (health.DatabaseStatus != "Healthy" || health.FileStorageStatus != "Healthy")
                health.OverallStatus = "Unhealthy";
            else if (health.RedisStatus != "Healthy" || health.SmtpStatus != "Healthy")
                health.OverallStatus = "Degraded";
            else
                health.OverallStatus = "Healthy";

            return APIResults<SystemHealthModel>.Success(health, _localizer[Messages.GetResultSuccess]);
        }

        public async Task<APIResults<List<SystemSettingChangeLogModel>>> GetRecentChanges(int top = 10)
        {
            var take = Math.Clamp(top, 1, 50);

            var recentSettings = await _dbSet.AsNoTracking()
                .Where(s => s.IsDelete != true)
                .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
                .Take(take)
                .Select(s => new
                {
                    s.Id,
                    s.SettingGroup,
                    s.SettingKey,
                    s.SystemSettingName,
                    s.SettingValue,
                    ChangedAt = s.UpdatedAt ?? s.CreatedAt,
                    ChangedBy = s.UpdatedBy ?? s.CreatedBy
                })
                .ToListAsync();

            var userIds = recentSettings
                .Where(x => x.ChangedBy.HasValue)
                .Select(x => x.ChangedBy!.Value)
                .Distinct()
                .ToList();

            var usersById = await _context.Users.AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    DisplayName = u.Employee != null && u.Employee.IsDelete != true && !string.IsNullOrWhiteSpace(u.Employee.EmployeeName)
                        ? u.Employee.EmployeeName: u.Username,
                    Avatar = u.Employee != null && u.Employee.IsDelete != true
                        ? u.Employee.Photo : null
                })
                .ToDictionaryAsync(u => u.Id);

            var result = recentSettings.Select(s =>
            {
                string? userName = null;
                string? avatar = null;

                if (s.ChangedBy.HasValue && usersById.TryGetValue(s.ChangedBy.Value, out var user))
                {
                    userName = user.DisplayName;
                    avatar = user.Avatar;
                }

                return new SystemSettingChangeLogModel
                {
                    Id = s.Id,
                    SettingGroup = s.SettingGroup,
                    SettingKey = s.SettingKey,
                    SystemSettingName = s.SystemSettingName,
                    SettingValue = s.SettingValue,
                    UpdatedAt = s.ChangedAt,
                    UpdatedBy = s.ChangedBy,
                    UpdatedByName = userName,
                    UpdatedByAvatar = avatar
                };
            }).ToList();

            return APIResults<List<SystemSettingChangeLogModel>>.Success(result, _localizer[Messages.GetListResultSuccess]);
        }

        private async Task<List<SystemSettingModel>> QuerySettingsByGroupAsync(string? group)
        {
            var trimmedGroup = string.IsNullOrWhiteSpace(group) ? null : group.Trim();
            var query = _dbSet.AsNoTracking().Where(s => s.IsDelete != true);

            if (trimmedGroup is not null)
                query = query.Where(s => s.SettingGroup == trimmedGroup);

            var dbItems = (await query
                .Select(s => new SystemSettingModel
                {
                    Id = s.Id,
                    SystemSettingCode = s.SystemSettingCode,
                    SystemSettingName = s.SystemSettingName,
                    SettingGroup = s.SettingGroup,
                    SettingKey = s.SettingKey,
                    SettingValue = s.SettingValue,
                    ValueType = s.ValueType,
                    IsDelete = s.IsDelete,
                    Note = s.Note,
                    CreatedAt = s.CreatedAt,
                    CreatedBy = s.CreatedBy,
                    UpdatedAt = s.UpdatedAt,
                    UpdatedBy = s.UpdatedBy
                })
                .ToListAsync())
                .Where(x => !string.IsNullOrWhiteSpace(x.SettingKey))
                .GroupBy(x => x.SettingKey!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt).First())
                .ToList();

            var existingKeys = dbItems
                .Select(x => x.SettingKey!.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var defaults = trimmedGroup is null
                ? DefaultSettings: DefaultSettings.Where(d => string.Equals(d.SettingGroup, trimmedGroup, StringComparison.OrdinalIgnoreCase));

            foreach (var d in defaults)
            {
                if (!existingKeys.Contains(d.SettingKey))
                {
                    dbItems.Add(new SystemSettingModel
                    {
                        Id = Guid.Empty,
                        SystemSettingCode = d.SettingKey,
                        SystemSettingName = d.SystemSettingName,
                        SettingGroup = d.SettingGroup,
                        SettingKey = d.SettingKey,
                        SettingValue = d.SettingValue,
                        ValueType = d.ValueType,
                        IsDelete = false
                    });
                }
            }

            return dbItems
                .OrderBy(s => s.SettingGroup)
                .ThenBy(s => s.SettingKey)
                .ToList();
        }

        private async Task<SystemSettingModel?> QueryLatestSettingByKeyAsync(string settingKey)
        {
            var dbItem = await _dbSet.AsNoTracking()
                .Where(s => s.IsDelete != true && s.SettingKey == settingKey)
                .OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt)
                .Select(s => new SystemSettingModel
                {
                    Id = s.Id,
                    SystemSettingCode = s.SystemSettingCode,
                    SystemSettingName = s.SystemSettingName,
                    SettingGroup = s.SettingGroup,
                    SettingKey = s.SettingKey,
                    SettingValue = s.SettingValue,
                    ValueType = s.ValueType,
                    IsDelete = s.IsDelete,
                    Note = s.Note,
                    CreatedAt = s.CreatedAt,
                    CreatedBy = s.CreatedBy,
                    UpdatedAt = s.UpdatedAt,
                    UpdatedBy = s.UpdatedBy
                })
                .FirstOrDefaultAsync();

            if (dbItem is not null)
                return dbItem;

            var defaultSetting = DefaultSettings.FirstOrDefault(d =>
                string.Equals(d.SettingKey, settingKey, StringComparison.OrdinalIgnoreCase));

            if (defaultSetting is null)
                return null;

            return new SystemSettingModel
            {
                Id = Guid.Empty,
                SystemSettingCode = defaultSetting.SettingKey,
                SystemSettingName = defaultSetting.SystemSettingName,
                SettingGroup = defaultSetting.SettingGroup,
                SettingKey = defaultSetting.SettingKey,
                SettingValue = defaultSetting.SettingValue,
                ValueType = defaultSetting.ValueType,
                IsDelete = false
            };
        }

        private async Task<SystemBrandingModel> QueryBrandingAsync()
        {
            var items = await _dbSet.AsNoTracking()
                .Where(s => s.IsDelete != true
                    && (s.SettingKey == "OrgName" || s.SettingKey == "OrgLogoUrl" || s.SettingKey == "IndustrySector"))
                .Select(s => new
                {
                    s.SettingKey,
                    s.SettingValue,
                    ChangedAt = s.UpdatedAt ?? s.CreatedAt
                })
                .ToListAsync();

            var valuesByKey = items
                .Where(x => !string.IsNullOrWhiteSpace(x.SettingKey))
                .GroupBy(x => x.SettingKey!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.ChangedAt).First().SettingValue,
                    StringComparer.OrdinalIgnoreCase);

            var defaultOrgName = DefaultSettings
                .FirstOrDefault(d => string.Equals(d.SettingKey, "OrgName", StringComparison.OrdinalIgnoreCase))
                ?.SettingValue ?? string.Empty;

            var defaultOrgLogoUrl = DefaultSettings
                .FirstOrDefault(d => string.Equals(d.SettingKey, "OrgLogoUrl", StringComparison.OrdinalIgnoreCase))
                ?.SettingValue ?? string.Empty;

            var defaultIndustrySector = DefaultSettings
                .FirstOrDefault(d => string.Equals(d.SettingKey, "IndustrySector", StringComparison.OrdinalIgnoreCase))
                ?.SettingValue ?? string.Empty;

            return new SystemBrandingModel
            {
                OrgName = valuesByKey.TryGetValue("OrgName", out var orgName) && !string.IsNullOrWhiteSpace(orgName)
                    ? orgName.Trim()
                    : defaultOrgName,
                OrgLogoUrl = valuesByKey.TryGetValue("OrgLogoUrl", out var orgLogoUrl)
                    ? (orgLogoUrl ?? string.Empty).Trim()
                    : defaultOrgLogoUrl,
                IndustrySector = valuesByKey.TryGetValue("IndustrySector", out var industrySector)
                    ? (industrySector ?? string.Empty).Trim()
                    : defaultIndustrySector
            };
        }

        #endregion
    }
}
