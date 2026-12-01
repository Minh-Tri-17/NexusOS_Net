using Microsoft.AspNetCore.Http;
using NexusOS.MB;

namespace NexusOS.BLL.Interfaces
{
    public interface IStorageService
    {
        string GetFileUrl(string fileName, string? subFolder = null);

        Task<APIResults<FileUploadModel>> SaveFileAsync(IFormFile file, string? subFolder = null);

        Task<APIResults<bool>> DeleteFileAsync(string? fileUrl);

        Task<APIResults<FileDownloadModel>> GetFileAsync(string fileUrl);
    }
}
