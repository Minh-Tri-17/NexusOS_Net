using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FileController : ControllerBase
    {
        #region Infrastructure

        private static readonly IReadOnlyDictionary<string, string[]> UploadPermissionMap =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["employees"] = [Permissions.EmployeeCreate, Permissions.EmployeeUpdate],
                ["candidates"] = [Permissions.CandidateCreate, Permissions.CandidateUpdate],
                ["leave-requests"] = [Permissions.LeaveRequestCreate, Permissions.LeaveRequestUpdate],
                ["common"] = [Permissions.SystemSettingUpdate]
            };

        private static readonly IReadOnlyDictionary<string, string[]> DownloadPermissionMap =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["employees"] = [Permissions.EmployeeView],
                ["candidates"] = [Permissions.CandidateView],
                ["leave-requests"] = [Permissions.LeaveRequestView],
                ["common"] = [Permissions.SystemSettingView]
            };

        private static readonly IReadOnlyDictionary<string, string[]> DeletePermissionMap =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["employees"] = [Permissions.EmployeeCreate, Permissions.EmployeeUpdate, Permissions.EmployeeDelete],
                ["candidates"] = [Permissions.CandidateCreate, Permissions.CandidateUpdate, Permissions.CandidateDelete],
                ["leave-requests"] = [Permissions.LeaveRequestCreate, Permissions.LeaveRequestUpdate, Permissions.LeaveRequestDelete],
                ["common"] = [Permissions.SystemSettingUpdate]
            };

        private readonly IStorageService _storageService;
        private readonly ICurrentUserService _currentUser;
        private readonly IPermissionService _permissionService;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public FileController(IStorageService storageService, ICurrentUserService currentUser,
            IPermissionService permissionService, IStringLocalizer<SharedResource> localizer)
        {
            _storageService = storageService;
            _currentUser = currentUser;
            _permissionService = permissionService;
            _localizer = localizer;
        }

        #endregion

        #region Custom Operations

        [HttpPost(nameof(Upload))]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<APIResults<FileUploadModel>>> Upload(IFormFile file, [FromQuery] string? subFolder = null)
        {
            var normalizedSubFolder = _storageService.NormalizeSubFolder(subFolder);
            if (!await HasAnyRequiredPermissionAsync(UploadPermissionMap, normalizedSubFolder))
                return ForbiddenResult<FileUploadModel>();

            var result = await _storageService.SaveFileAsync(file, normalizedSubFolder);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(nameof(Download))]
        public async Task<IActionResult> Download([FromQuery] string fileUrl)
        {
            if (!_storageService.TryExtractSubFolder(fileUrl, out var subFolder)
                || !await HasAnyRequiredPermissionAsync(DownloadPermissionMap, subFolder))
                return ForbiddenResult<object>();

            var result = await _storageService.GetFileAsync(fileUrl);
            if (!result.IsSuccess || result.Result == null)
                return NotFound(result);

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Cache-Control"] = "private, no-store";

            return File(result.Result.Stream, result.Result.ContentType, result.Result.FileName);
        }

        [HttpDelete(nameof(Delete))]
        public async Task<ActionResult<APIResults<bool>>> Delete([FromQuery] string fileUrl)
        {
            if (!_storageService.TryExtractSubFolder(fileUrl, out var subFolder)
                || !await HasAnyRequiredPermissionAsync(DeletePermissionMap, subFolder))
                return ForbiddenResult<bool>();

            if (await _storageService.IsFileReferencedAsync(fileUrl))
                return ForbiddenResult<bool>();

            var result = await _storageService.DeleteFileAsync(fileUrl);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        #endregion

        #region Helpers

        private async Task<bool> HasAnyRequiredPermissionAsync(IReadOnlyDictionary<string, string[]> permissionMap,
            string subFolder)
        {
            var userId = _currentUser.UserId;
            if (userId == Guid.Empty || !permissionMap.TryGetValue(subFolder, out var requiredPermissions))
                return false;

            var userPermissions = await _permissionService.GetUserPermissions(userId);
            return requiredPermissions.Any(userPermissions.Contains);
        }

        private ObjectResult ForbiddenResult<T>()
        {
            return new ObjectResult(APIResults<T>.Failure(_localizer[Messages.Forbidden]))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        #endregion
    }
}
