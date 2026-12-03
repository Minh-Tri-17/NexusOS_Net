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
    public class MailHistoryService : BaseService<MailHistory, MailHistoryModel>, IMailHistoryService
    {
        #region Infrastructure

        private const string VersionKey = "mail_history:paging:version";
        private readonly IRedisCacheService _cache;
        private readonly CacheHelpers _cacheHelper;

        public MailHistoryService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, IRedisCacheService cache, CacheHelpers cacheHelper)
            : base(context, currentUser, localizer)
        {
            _cache = cache;
            _cacheHelper = cacheHelper;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<PagingResults<MailHistoryModel>>> GetPaging(FilterModel filter)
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
                    cacheKey = $"mail_history:paging:{version}:{hash}";

                    var cached = await _cache.GetAsync<PagingResults<MailHistoryModel>>(cacheKey);
                    if (cached is not null)
                        return APIResults<PagingResults<MailHistoryModel>>.Success(cached, _localizer[Messages.GetListResultSuccess]);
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

        public override async Task<APIResults<bool>> Create(MailHistoryModel request)
        {
            var result = await base.Create(request);

            if (result.Result == true)
                await _cacheHelper.InvalidateCacheAsync(VersionKey);

            return result;
        }

        public override async Task<APIResults<bool>> Update(MailHistoryModel request)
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

        protected override IQueryable<MailHistoryModel> ProjectToModel(IQueryable<MailHistory> query)
        {
            return query.Select(s => new MailHistoryModel
            {
                Id = s.Id,
                MailTemplateId = s.MailTemplateId,
                EntityId = s.EntityId,
                EntityType = s.EntityType,
                ReceiverEmail = s.ReceiverEmail,
                MailSubject = s.MailSubject,
                MailBody = s.MailBody,
                SentStatus = s.SentStatus,
                Note = s.Note,
                CreatedAt = s.CreatedAt,
                CreatedBy = s.CreatedBy,
                UpdatedAt = s.UpdatedAt,
                UpdatedBy = s.UpdatedBy,

                MailTemplateName = s.MailTemplate != null && s.MailTemplate.IsDelete != true
                    ? s.MailTemplate.MailTemplateName : null
            });
        }

        #endregion

        #region Custom Operations

        #endregion
    }
}
