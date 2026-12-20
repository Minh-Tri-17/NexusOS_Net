using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NexusOS.Util
{
    public class CacheHelpers
    {
        private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(30); // Thời gian tạm tắt cache khi Redis gặp sự cố
        private readonly IConnectionMultiplexer _redis;
        private readonly IDistributedCache _cache;
        private long _disabledUntilTick; // Mốc thời gian (ms từ lúc server khởi động) kết thúc cooldown
        public bool IsCacheDisabled => !_redis.IsConnected || Environment.TickCount64 < Volatile.Read(ref _disabledUntilTick); // Tắt cache nếu Redis mất kết nối hoặc đang trong thời gian cooldown

        public CacheHelpers(IConnectionMultiplexer redis, IDistributedCache cache)
        {
            _redis = redis;
            _cache = cache;
        }

        public async Task<string> GetCacheVersionAsync(string key)
        {
            var db = _redis.GetDatabase();
            var version = await db.StringGetAsync(key);

            return version.HasValue ? version.ToString() : "0";
        }

        public async Task<T> GetOrSetAsync<T>(string versionKey, Func<string, string> cacheKeyFactory,
            Func<Task<T>> dataFactory, TimeSpan expiration)
        {
            if (IsCacheDisabled)
                return await dataFactory();

            for (int attempt = 0; attempt < 2; attempt++)
            {
                string version;
                string cacheKey;
                string? json;

                try
                {
                    version = await GetCacheVersionAsync(versionKey);
                    cacheKey = cacheKeyFactory(version);
                    json = await _cache.GetStringAsync(cacheKey);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    DisableCache();
                    return await dataFactory();
                }

                if (json is not null)
                {
                    try
                    {
                        var cached = JsonSerializer.Deserialize<T>(json);
                        if (cached is not null)
                            return cached;
                    }
                    catch (JsonException)
                    {
                        // Bỏ qua cache bị lỗi định dạng và truy vấn lại từ DB
                    }
                }

                var data = await dataFactory();

                if (data is null)
                    return data;

                try
                {
                    // Kiểm tra dữ liệu có bị cập nhật trong lúc đang truy vấn DB không
                    var currentVersion = await GetCacheVersionAsync(versionKey);
                    if (version != currentVersion)
                        continue;

                    var options = new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = expiration
                    };

                    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(data), options);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    DisableCache();
                }

                return data;
            }

            return await dataFactory();
        }

        public async Task InvalidateCacheAsync(string key)
        {
            if (IsCacheDisabled)
                return;

            try
            {
                await _redis.GetDatabase().StringIncrementAsync(key);
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException)
            {
                DisableCache();
            }
        }

        public void DisableCache()
        {
            // Đặt mốc hết hạn tạm tắt cache (hiện tại + Cooldown) an toàn đa luồng (Interlocked.Exchange), 
            // dùng TickCount64 để không bị lệch khi đổi giờ hệ thống
            Interlocked.Exchange(ref _disabledUntilTick, Environment.TickCount64 + (long)Cooldown.TotalMilliseconds);
        }

        public static string CreateHash(object value)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value))));
        }
    }
}
