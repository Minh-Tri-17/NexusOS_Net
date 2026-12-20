using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class NotificationHistoryService : BaseService<NotificationHistory, NotificationHistoryModel>, INotificationHistoryService
    {
        #region Infrastructure

        private const string VersionKey = "notification_history:paging:version";
        private readonly CacheHelpers _cacheHelper;

        public NotificationHistoryService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, CacheHelpers cacheHelper)
            : base(context, currentUser, localizer)
        {
            _cacheHelper = cacheHelper;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<PagingResults<NotificationHistoryModel>>> GetPaging(FilterModel filter)
        {
            if (DataHelpers.GetBool(filter.IsExport))
                return await base.GetPaging(filter);

            var hash = CacheHelpers.CreateHash(filter);
            var pageResult = await _cacheHelper.GetOrSetAsync(
                VersionKey,
                version => $"notification_history:paging:{version}:{hash}",
                async () => (await base.GetPaging(filter)).Result,
                TimeSpan.FromMinutes(5));

            return APIResults<PagingResults<NotificationHistoryModel>>.Success(pageResult!, _localizer[Messages.GetListResultSuccess]);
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
