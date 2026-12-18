using Microsoft.AspNetCore.Http;
using NexusOS.MB;

namespace NexusOS.BLL.Interfaces
{
    public interface IStorageService
    {
        string GetFileUrl(string fileName, string? subFolder = null);

        string NormalizeSubFolder(string? subFolder);

        bool TryExtractSubFolder(string? fileUrl, out string subFolder);

        Task<bool> IsFileReferencedAsync(string? fileUrl);

        Task<APIResults<FileUploadModel>> SaveFileAsync(IFormFile file, string? subFolder = null);

        Task<APIResults<bool>> DeleteFileAsync(string? fileUrl);

        Task<APIResults<FileDownloadModel>> GetFileAsync(string fileUrl);
    }
}
