using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;
using StackExchange.Redis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NexusOS.BLL.Services
{
    public class NotificationHistoryService : BaseService<NotificationHistory, NotificationHistoryModel>, INotificationHistoryService
    {
        #region Infrastructure

        private const string VersionKey = "notification_history:paging:version";
        private readonly IRedisCacheService _cache;
        private readonly CacheHelpers _cacheHelper;

        public NotificationHistoryService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, IRedisCacheService cache, CacheHelpers cacheHelper)
            : base(context, currentUser, localizer)
        {
            _cache = cache;
            _cacheHelper = cacheHelper;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<PagingResults<NotificationHistoryModel>>> GetPaging(FilterModel filter)
        {
            if (DataHelpers.GetBool(filter.IsExport) || _cacheHelper.IsCacheDisabled)
                return await base.GetPaging(filter);

            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(filter))));

            for (int attempt = 0; attempt < 2; attempt++)
            {
                string version;
                string cacheKey;

                try
                {
                    version = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    cacheKey = $"notification_history:paging:{version}:{hash}";

                    var cached = await _cache.GetAsync<PagingResults<NotificationHistoryModel>>(cacheKey);
                    if (cached is not null)
                        return APIResults<PagingResults<NotificationHistoryModel>>.Success(cached, _localizer[Messages.GetListResultSuccess]);
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    _cacheHelper.DisableCache();
                    return await base.GetPaging(filter);
                }

                var result = await base.GetPaging(filter);

                try
                {
                    // Kiểm tra dữ liệu có bị cập nhật trong lúc GetPaging truy vấn SQL không
                    var currentVersion = await _cacheHelper.GetCacheVersionAsync(VersionKey);
                    if (version != currentVersion)
                        continue;

                    if (result.Result is not null)
                        await _cache.SetAsync(cacheKey, result.Result, TimeSpan.FromMinutes(5));
                }
                catch (Exception ex) when (ex is RedisException or TimeoutException)
                {
                    _cacheHelper.DisableCache();
                }

                return result;
            }

            return await base.GetPaging(filter);
        }

        public override async Task<APIResults<bool>> Create(NotificationHistoryModel request)
        {
            var result = await base.Create(request);

            if (result.Result == true)
                await _cacheHelper.InvalidateCacheAsync(VersionKey);

            return result;
        }

        public override async Task<APIResults<bool>> Update(NotificationHistoryModel request)
        {
            var result = await base.Update(request);

            if (result.Result == true)
                await _cacheHelper.InvalidateCacheAsync(VersionKey);

            return result;
        }

        public override async Task<APIResults<bool>> SoftDelete(List<Guid> ids)
        {
            var result = await base.SoftDelete(ids);

            if (result.Result == true)
                await _cacheHelper.InvalidateCacheAsync(VersionKey);

            return result;
        }

        public override async Task<APIResults<bool>> HardDelete(List<Guid> ids)
        {
            var result = await base.HardDelete(ids);

            if (result.Result == true)
                await _cacheHelper.InvalidateCacheAsync(VersionKey);

            return result;
        }

        public override async Task<APIResults<bool>> Import(IFormFile fileImport)
        {
            var result = await base.Import(fileImport);

            if (result.Result == true)
                await _cacheHelper.InvalidateCacheAsync(VersionKey);

            return result;
        }

        protected override IQueryable<NotificationHistoryModel> ProjectToModel(IQueryable<NotificationHistory> query)
        {
            return query.Select(s => new NotificationHistoryModel
            {
                Id = s.Id,
                NotificationTemplateId = s.NotificationTemplateId,
                ReceiverId = s.ReceiverId,
                EntityId = s.EntityId,
                EntityType = s.EntityType,
                NotificationSubject = s.NotificationSubject,
                NotificationBody = s.NotificationBody,
                IsRead = s.IsRead,
                ReadAt = s.ReadAt,
                SentStatus = s.SentStatus,
                Note = s.Note,
                CreatedAt = s.CreatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedAt = s.UpdatedAt,
                UpdatedBy = s.UpdatedBy,

                NotificationTemplateName = s.NotificationTemplate != null && s.NotificationTemplate.IsDelete != true
                    ? s.NotificationTemplate.NotificationTemplateName : null,
                ReceiverName = s.Receiver != null && s.Receiver.IsDelete != true
                    ? s.Receiver.Username : null
            });
        }

        #endregion

        #region Custom Operations

        #endregion
    }
}
