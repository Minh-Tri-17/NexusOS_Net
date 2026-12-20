using StackExchange.Redis;

namespace NexusOS.Util
{
    public class CacheHelpers
    {
        private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(30); // Thời gian tạm tắt cache khi Redis gặp sự cố
        private readonly IConnectionMultiplexer _redis;
        private long _disabledUntilTick; // Mốc thời gian (ms từ lúc server khởi động) kết thúc cooldown
        public bool IsCacheDisabled => !_redis.IsConnected || Environment.TickCount64 < Volatile.Read(ref _disabledUntilTick); // Tắt cache nếu Redis mất kết nối hoặc đang trong thời gian cooldown

        public CacheHelpers(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task<string> GetCacheVersionAsync(string key)
        {
            var db = _redis.GetDatabase();
            var version = await db.StringGetAsync(key);

            return version.HasValue ? version.ToString() : "0";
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
    }
}
