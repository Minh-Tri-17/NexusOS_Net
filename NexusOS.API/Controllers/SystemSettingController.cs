using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusOS.API.Filters;
using NexusOS.BLL.Interfaces;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [ServiceFilter(typeof(ConventionPermissionFilter))]
    public class SystemSettingController : ControllerBase
    {
        #region Infrastructure

        private readonly ISystemSettingService _service;

        public SystemSettingController(ISystemSettingService service)
        {
            _service = service;
        }

        #endregion

        #region Custom Operations

        [HttpGet(nameof(GetAllSettings))]
        [HasPermission(Permissions.SystemSettingView)]
        public async Task<ActionResult<APIResults<List<SystemSettingModel>>>> GetAllSettings([FromQuery] string? group = null)
        {
            var result = await _service.GetAllSettings(group);
            return Ok(result);
        }

        [HttpGet(nameof(GetLatestSetting))]
        [HasPermission(Permissions.SystemSettingView)]
        public async Task<ActionResult<APIResults<SystemSettingModel>>> GetLatestSetting([FromQuery] string settingKey)
        {
            var result = await _service.GetLatestSetting(settingKey);
            return Ok(result);
        }

        [HttpGet(nameof(GetBranding))]
        [AllowAnonymous]
        public async Task<ActionResult<APIResults<SystemBrandingModel>>> GetBranding()
        {
            var result = await _service.GetBranding();
            return Ok(result);
        }

        [HttpPatch(nameof(SaveBatch))]
        [HasPermission(Permissions.SystemSettingUpdate)]
        public async Task<ActionResult<APIResults<bool>>> SaveBatch([FromBody] List<SystemSettingBatchItemModel> items)
        {
            var result = await _service.SaveBatch(items);
            return Ok(result);
        }

        [HttpPost(nameof(ResetDefaults))]
        [HasPermission(Permissions.SystemSettingUpdate)]
        public async Task<ActionResult<APIResults<bool>>> ResetDefaults()
        {
            var result = await _service.ResetDefaults();
            return Ok(result);
        }

        [HttpGet(nameof(GetSystemHealth))]
        [HasPermission(Permissions.SystemSettingView)]
        public async Task<ActionResult<APIResults<SystemHealthModel>>> GetSystemHealth()
        {
            var result = await _service.GetSystemHealth();
            return Ok(result);
        }

        [HttpGet(nameof(GetRecentChanges))]
        [HasPermission(Permissions.SystemSettingView)]
        public async Task<ActionResult<APIResults<List<SystemSettingChangeLogModel>>>> GetRecentChanges([FromQuery] int top = 10)
        {
            var result = await _service.GetRecentChanges(top);
            return Ok(result);
        }

        #endregion
    }
}
