
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class RolePermissionService : BaseService<RolePermission, RolePermissionModel>, IRolePermissionService
    {
        #region Infrastructure

        private readonly IPermissionService _permissionService;

        public RolePermissionService(NexusOsContext context, ICurrentUserService currentUser,
            IStringLocalizer<SharedResource> localizer, IPermissionService permissionService) : base(context, currentUser, localizer)
        {
            _permissionService = permissionService;
        }

        #endregion

        #region Default Operations

        protected override async Task AfterSaveAsync(RolePermissionModel request, RolePermission entity)
        {
            await _permissionService.InvalidatePermissionCache();
        }

        public override async Task<APIResults<bool>> SoftDelete(List<Guid> ids)
        {
            var result = await base.SoftDelete(ids);
            if (result.IsSuccess)
                await _permissionService.InvalidatePermissionCache();

            return result;
        }

        public override async Task<APIResults<bool>> HardDelete(List<Guid> ids)
        {
            var result = await base.HardDelete(ids);
            if (result.IsSuccess)
                await _permissionService.InvalidatePermissionCache();

            return result;
        }

        #endregion

        #region Custom Operations

        #endregion
    }
}
