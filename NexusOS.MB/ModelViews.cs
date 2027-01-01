using Microsoft.AspNetCore.Http;
using NexusOS.DAL.Models;
using System.ComponentModel.DataAnnotations;

namespace NexusOS.MB
{
    #region Model base

    public class MailModel
    {
        [Required]
        public string? To { get; set; }
        public string? Subject { get; set; }
        public string? Body { get; set; }
        public List<string> CC { get; set; } = new List<string>();
        public List<string> BCC { get; set; } = new List<string>();
        public List<IFormFile>? Attachments { get; set; }
    }

    public class OTPModel
    {
        public string? Otp { get; set; }
        public string? Email { get; set; }
    }

    public class OtpEntry
    {
        public string Hashed { get; set; } = string.Empty;
        public string Salt { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public int AttemptsLeft { get; set; } = 3;
        public bool IsVerified { get; set; } = false;
    }

    public class FilterModel
    {
        public bool AllowPaging { get; set; } = true;
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public bool IsExport { get; set; } = false;
        public Guid? IdMain { get; set; }
        public List<FilterItemModel> Filters { get; set; } = new List<FilterItemModel>();
    }

    public class FilterItemModel
    {
        public string? FilterName { get; set; }
        public string? FilterValue { get; set; }
        public string? FilterType { get; set; }
        public string? FilterOperator { get; set; }
    }

    public class FileStorageSettings
    {
        public string RootFolder { get; set; } = "Uploads";
        public string RequestPath { get; set; } = "/uploads";
        public long MaxImageSizeBytes { get; set; } = 10 * 1024 * 1024; // 10 MB
        public long MaxDocumentSizeBytes { get; set; } = 20 * 1024 * 1024; // 20 MB
        public List<string> AllowedImageExtensions { get; set; } = new() { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        public List<string> AllowedDocumentExtensions { get; set; } = new() { ".pdf", ".doc", ".docx", ".xls", ".xlsx" };
        public List<string> AllowedSubFolders { get; set; } = new() { "employees", "candidates", "leaves", "common" };
    }

    public class FileUploadModel
    {
        public string Url { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string SubFolder { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
    }

    public class FileDownloadModel
    {
        public Stream Stream { get; set; } = Stream.Null;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/octet-stream";
    }

    #endregion

    #region Model database

    public partial class CatCountryModel : CatCountry
    {

    }

    public partial class CatProvinceModel : CatProvince
    {
        public string? CountryName { get; set; }
    }

    public partial class CatWardModel : CatWard
    {
        public string? ProvinceName { get; set; }
    }

    public partial class CatDepartmentModel : CatDepartment
    {
        public string? ManagerName { get; set; }
    }

    public partial class CatLeaveTypeModel : CatLeaveType
    {

    }

    public partial class CatOvertimeTypeModel : CatOvertimeType
    {

    }

    public partial class CatContractTypeModel : CatContractType
    {

    }

    public partial class CatJobTitleModel : CatJobTitle
    {

    }

    public partial class EmployeeModel : Employee
    {
        public string? CountryName { get; set; }
        public string? ProvinceName { get; set; }
        public string? WardName { get; set; }
        public string? JobTitleName { get; set; }
        public string? DepartmentName { get; set; }
        public string? ContractName { get; set; }
        public string? ContractTypeName { get; set; }
        public string? ManagerName { get; set; }
    }

    public partial class LeaveModel : Leave
    {
        public string? LeaveTypeName { get; set; }
        public string? EmployeeName { get; set; }
        public string? Photo { get; set; }
        public decimal MonthlyTotalDays { get; set; }
        public int MonthlyCapPercent { get; set; }
        public string? MonthlyCapStatus { get; set; }
    }

    public partial class OvertimeModel : Overtime
    {
        public string? OvertimeTypeName { get; set; }
        public string? EmployeeName { get; set; }
        public string? Photo { get; set; }
    }

    public partial class ContractModel : Contract
    {
        public string? ContractTypeName { get; set; }
        public string? EmployeeName { get; set; }
    }

    public partial class CandidateModel : Candidate
    {
        public string? DepartmentName { get; set; }
        public string? JobTitleName { get; set; }
    }

    public partial class UserModel : User
    {
        public bool Remember { get; set; } = false;
        public string? Password { get; set; }
        public List<string>? RoleIds { get; set; }
        public string? EmployeeName { get; set; }
    }

    public partial class RoleModel : Role
    {
        public List<RolePermission>? Permissions { get; set; }
    }

    public partial class UserRoleModel : UserRole
    {

    }

    public partial class RolePermissionModel : RolePermission
    {

    }

    public partial class MailHistoryModel : MailHistory
    {
        public string? MailTemplateName { get; set; }
    }

    public partial class MailTemplateModel : MailTemplate
    {

    }

    public partial class NotificationHistoryModel : NotificationHistory
    {
        public string? NotificationTemplateName { get; set; }
        public string? ReceiverName { get; set; }
    }

    public partial class NotificationTemplateModel : NotificationTemplate
    {

    }

    public partial class SystemSettingModel : SystemSetting
    {

    }

    public class SystemSettingBatchItemModel
    {
        public string SettingGroup { get; set; } = string.Empty;
        public string SettingKey { get; set; } = string.Empty;
        public string? SettingValue { get; set; }
        public string? ValueType { get; set; }
        public string? SystemSettingName { get; set; }
        public string? Note { get; set; }
    }

    public class SystemHealthModel
    {
        public string? OverallStatus { get; set; }
        public string? DatabaseStatus { get; set; }
        public string? RedisStatus { get; set; }
        public string? SmtpStatus { get; set; }
        public string? FileStorageStatus { get; set; }
        public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
    }

    public class SystemSettingChangeLogModel
    {
        public Guid Id { get; set; }
        public string? SettingGroup { get; set; }
        public string? SettingKey { get; set; }
        public string? SystemSettingName { get; set; }
        public string? SettingValue { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public Guid? UpdatedBy { get; set; }
        public string? UpdatedByName { get; set; }
        public string? UpdatedByAvatar { get; set; }
    }

    public class SystemBrandingModel
    {
        public string OrgName { get; set; } = string.Empty;
        public string OrgLogoUrl { get; set; } = string.Empty;
        public string IndustrySector { get; set; } = string.Empty;
    }

    public class UserAccessModel
    {
        public string? RoleName { get; set; }
        public List<string> Permissions { get; set; } = new List<string>();
    }

    #endregion
}
