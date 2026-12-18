using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using NexusOS.BLL.Interfaces;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;

namespace NexusOS.BLL.Services
{
    public class StorageService : IStorageService
    {
        private readonly FileStorageSettings _settings;
        private readonly string _rootFolder;
        private readonly string _requestPath;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly NexusOsContext _context;

        private static readonly IReadOnlyDictionary<string, string> MimeTypeMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = "image/jpeg",
                [".jpeg"] = "image/jpeg",
                [".png"] = "image/png",
                [".webp"] = "image/webp",
                [".gif"] = "image/gif",
                [".pdf"] = "application/pdf",
                [".doc"] = "application/msword",
                [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                [".xls"] = "application/vnd.ms-excel",
                [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            };

        public StorageService(IHostEnvironment hostEnvironment, IConfiguration configuration,
            IStringLocalizer<SharedResource> localizer, NexusOsContext context)
        {
            _localizer = localizer;
            _context = context;
            _settings = configuration.GetSection(AppConstants.FileStorageSection).Get<FileStorageSettings>()
                ?? new FileStorageSettings();

            var configuredRoot = string.IsNullOrWhiteSpace(_settings.RootFolder)
                ? AppConstants.DefaultUploadFolder : _settings.RootFolder;
            _rootFolder = Path.GetFullPath(Path.Combine(hostEnvironment.ContentRootPath, configuredRoot));

            var configuredRequestPath = string.IsNullOrWhiteSpace(_settings.RequestPath)
                ? AppConstants.DefaultUploadRequestPath : _settings.RequestPath;
            _requestPath = "/" + configuredRequestPath.Trim('/');
        }

        public string NormalizeSubFolder(string? subFolder)
        {
            return string.IsNullOrWhiteSpace(subFolder)
                ? AppConstants.DefaultSubFolder : subFolder.Trim().Trim('/', '\\').ToLowerInvariant();
        }

        public bool TryExtractSubFolder(string? fileUrl, out string subFolder)
        {
            subFolder = string.Empty;
            if (string.IsNullOrWhiteSpace(fileUrl))
                return false;

            var segments = ExtractValidatedRelativeSegments(fileUrl);
            if (segments == null || segments.Length < 2)
                return false;

            var combinedPath = Path.GetFullPath(Path.Combine(new[] { _rootFolder }.Concat(segments).ToArray()));
            if (!IsPathInsideRoot(combinedPath))
                return false;

            subFolder = segments[0].ToLowerInvariant();
            return true;
        }

        public async Task<bool> IsFileReferencedAsync(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
                return false;

            var segments = ExtractValidatedRelativeSegments(fileUrl);
            if (segments == null || segments.Length < 2)
                return false;

            var canonicalUrl = $"{_requestPath}/{string.Join('/', segments)}".ToLowerInvariant();
            var subFolder = segments[0].ToLowerInvariant();

            return subFolder switch
            {
                "employees" => await _context.Employees.AsNoTracking()
                    .AnyAsync(e => e.IsDelete != true && e.Photo != null && e.Photo.ToLower() == canonicalUrl),
                "candidates" => await _context.Candidates.AsNoTracking()
                    .AnyAsync(c => c.IsDelete != true
                        && ((c.Photo != null && c.Photo.ToLower() == canonicalUrl)
                            || (c.FileAttach != null && c.FileAttach.ToLower() == canonicalUrl))),
                "leave-requests" => await _context.LeaveRequests.AsNoTracking()
                    .AnyAsync(l => l.IsDelete != true && l.FileAttach != null && l.FileAttach.ToLower() == canonicalUrl),
                "common" => await _context.SystemSettings.AsNoTracking()
                    .AnyAsync(s => s.IsDelete != true && s.SettingValue != null && s.SettingValue.ToLower() == canonicalUrl),
                _ => false
            };
        }

        public string GetFileUrl(string fileName, string? subFolder = null)
        {
            var safeFileName = Path.GetFileName(fileName);
            var normalizedSubFolder = NormalizeSubFolder(subFolder);

            return $"{_requestPath}/{normalizedSubFolder}/{safeFileName}";
        }

        public async Task<APIResults<FileUploadModel>> SaveFileAsync(IFormFile file, string? subFolder = null)
        {
            if (file == null || file.Length <= 0)
                return APIResults<FileUploadModel>.Failure(_localizer[AppConstants.FileNotFound]);

            var normalizedSubFolder = NormalizeSubFolder(subFolder);

            if (!_settings.AllowedSubFolders.Any(f => string.Equals(f, normalizedSubFolder, StringComparison.OrdinalIgnoreCase)))
                return APIResults<FileUploadModel>.Failure(_localizer[Messages.InvalidSubFolder]);

            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(extension))
                return APIResults<FileUploadModel>.Failure(_localizer[Messages.InvalidFileExtension]);

            bool isImage = _settings.AllowedImageExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
            bool isDocument = _settings.AllowedDocumentExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));

            if (!isImage && !isDocument)
                return APIResults<FileUploadModel>.Failure(_localizer[Messages.InvalidFileExtension]);

            long maxAllowedSize = isImage ? _settings.MaxImageSizeBytes : _settings.MaxDocumentSizeBytes;
            if (file.Length > maxAllowedSize)
            {
                var maxMb = Math.Round(maxAllowedSize / (1024d * 1024d), 2);
                return APIResults<FileUploadModel>.Failure(_localizer[Messages.FileSizeExceeded, maxMb]);
            }

            var targetFolder = Path.GetFullPath(Path.Combine(_rootFolder, normalizedSubFolder));
            if (!IsPathInsideRoot(targetFolder))
                return APIResults<FileUploadModel>.Failure(_localizer[Messages.InvalidFilePath]);

            if (!Directory.Exists(targetFolder))
                Directory.CreateDirectory(targetFolder);

            var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            var fullFilePath = Path.GetFullPath(Path.Combine(targetFolder, uniqueFileName));

            if (!IsPathInsideRoot(fullFilePath))
                return APIResults<FileUploadModel>.Failure(_localizer[Messages.InvalidFilePath]);

            await using (var output = new FileStream(
                fullFilePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await file.CopyToAsync(output);
            }

            var contentType = MimeTypeMap.TryGetValue(extension, out var mappedMime)
                ? mappedMime : (string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);

            var uploadResult = new FileUploadModel
            {
                Url = GetFileUrl(uniqueFileName, normalizedSubFolder),
                FileName = uniqueFileName,
                OriginalFileName = Path.GetFileName(file.FileName),
                SubFolder = normalizedSubFolder,
                ContentType = contentType,
                Size = file.Length
            };

            return APIResults<FileUploadModel>.Success(uploadResult, _localizer[Messages.UploadFileSuccess]);
        }

        public Task<APIResults<bool>> DeleteFileAsync(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
                return Task.FromResult(APIResults<bool>.Failure(_localizer[Messages.InvalidFilePath]));

            var fullPath = ResolvePhysicalPath(fileUrl);

            if (fullPath == null)
                return Task.FromResult(APIResults<bool>.Failure(_localizer[Messages.InvalidFilePath]));

            if (!File.Exists(fullPath))
                return Task.FromResult(APIResults<bool>.Failure(_localizer[AppConstants.FileNotFound]));

            File.Delete(fullPath);
            return Task.FromResult(APIResults<bool>.Success(true, _localizer[Messages.DeleteFileSuccess]));
        }

        public Task<APIResults<FileDownloadModel>> GetFileAsync(string fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
                return Task.FromResult(APIResults<FileDownloadModel>.Failure(_localizer[Messages.InvalidFilePath]));

            var fullPath = ResolvePhysicalPath(fileUrl);

            if (fullPath == null)
                return Task.FromResult(APIResults<FileDownloadModel>.Failure(_localizer[Messages.InvalidFilePath]));

            if (!File.Exists(fullPath))
                return Task.FromResult(APIResults<FileDownloadModel>.Failure(_localizer[AppConstants.FileNotFound]));

            var fileName = Path.GetFileName(fullPath);
            var extension = Path.GetExtension(fileName);
            var contentType = !string.IsNullOrWhiteSpace(extension) && MimeTypeMap.TryGetValue(extension, out var mappedMime)
                ? mappedMime : "application/octet-stream";

            var stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);

            var result = new FileDownloadModel
            {
                Stream = stream,
                FileName = fileName,
                ContentType = contentType
            };

            return Task.FromResult(APIResults<FileDownloadModel>.Success(result, _localizer[Messages.GetResultSuccess]));
        }

        private string[]? ExtractValidatedRelativeSegments(string fileUrl)
        {
            var normalized = fileUrl.Trim().Replace('\\', '/');

            // Nếu là URL đầy đủ (http/https), chỉ lấy phần path nếu thuộc storage cục bộ
            if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
                normalized = uri.AbsolutePath;

            if (normalized.StartsWith(_requestPath + "/", StringComparison.OrdinalIgnoreCase))
                normalized = normalized.Substring(_requestPath.Length + 1);
            else if (normalized.StartsWith("/", StringComparison.Ordinal))
                // Không thuộc RequestPath của storage cục bộ -> từ chối
                return null;

            if (string.IsNullOrWhiteSpace(normalized))
                return null;

            // Chặn tấn công nhảy ngược thư mục (Path Traversal) như ../../appsettings.json
            var relativeSegments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (relativeSegments.Length == 0 || relativeSegments.Any(s => s is "." or ".."))
                return null;

            return relativeSegments;
        }

        /// <summary>
        /// Chuyển đổi URL/đường dẫn thành đường dẫn vật lý an toàn trong _rootFolder.
        /// </summary>
        private string? ResolvePhysicalPath(string fileUrl)
        {
            var relativeSegments = ExtractValidatedRelativeSegments(fileUrl);
            if (relativeSegments == null)
                return null;

            var combinedPath = Path.GetFullPath(Path.Combine(new[] { _rootFolder }.Concat(relativeSegments).ToArray()));
            return IsPathInsideRoot(combinedPath) ? combinedPath : null;
        }

        /// <summary>
        /// Kiểm tra đường dẫn có nằm trong thư mục gốc (_rootFolder) để chặn truy cập trái phép.
        /// </summary>
        private bool IsPathInsideRoot(string fullPath)
        {
            var rootWithSeparator = _rootFolder.EndsWith(Path.DirectorySeparatorChar)
                ? _rootFolder : _rootFolder + Path.DirectorySeparatorChar;

            return fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase);
        }
    }
}
