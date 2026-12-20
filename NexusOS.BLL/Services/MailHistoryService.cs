using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class MailHistoryService : BaseService<MailHistory, MailHistoryModel>, IMailHistoryService
    {
        #region Infrastructure

        private const string VersionKey = "mail_history:paging:version";
        private readonly CacheHelpers _cacheHelper;

        public MailHistoryService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, CacheHelpers cacheHelper)
            : base(context, currentUser, localizer)
        {
            _cacheHelper = cacheHelper;
        }

        #endregion

        #region Default Operations

        public override async Task<APIResults<PagingResults<MailHistoryModel>>> GetPaging(FilterModel filter)
        {
            if (DataHelpers.GetBool(filter.IsExport))
                return await base.GetPaging(filter);

            var hash = CacheHelpers.CreateHash(filter);
            var pageResult = await _cacheHelper.GetOrSetAsync(
                VersionKey,
                version => $"mail_history:paging:{version}:{hash}",
                async () => (await base.GetPaging(filter)).Result,
                TimeSpan.FromMinutes(5));

            return APIResults<PagingResults<MailHistoryModel>>.Success(pageResult!, _localizer[Messages.GetListResultSuccess]);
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
