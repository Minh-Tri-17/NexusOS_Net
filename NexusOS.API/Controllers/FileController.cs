using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexusOS.BLL.Interfaces;
using NexusOS.MB;

namespace NexusOS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FileController : ControllerBase
    {
        #region Infrastructure

        private readonly IStorageService _storageService;

        public FileController(IStorageService storageService)
        {
            _storageService = storageService;
        }

        #endregion

        #region Custom Operations

        [HttpPost(nameof(Upload))]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<APIResults<FileUploadModel>>> Upload(IFormFile file, [FromQuery] string? subFolder = null)
        {
            var result = await _storageService.SaveFileAsync(file, subFolder);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(nameof(Download))]
        public async Task<IActionResult> Download([FromQuery] string fileUrl)
        {
            var result = await _storageService.GetFileAsync(fileUrl);
            if (!result.IsSuccess || result.Result == null)
                return NotFound(result);

            return File(result.Result.Stream, result.Result.ContentType, result.Result.FileName);
        }

        [HttpDelete(nameof(Delete))]
        public async Task<ActionResult<APIResults<bool>>> Delete([FromQuery] string fileUrl)
        {
            var result = await _storageService.DeleteFileAsync(fileUrl);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        #endregion
    }
}
