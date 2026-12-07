using NexusOS.MB;

namespace NexusOS.BLL.Interfaces
{
    public interface ISystemSettingService
    {
        Task<APIResults<List<SystemSettingModel>>> GetAllSettings(string? group = null);
        Task<APIResults<SystemSettingModel>> GetLatestSetting(string settingKey);
        Task<APIResults<SystemBrandingModel>> GetBranding();
        Task<APIResults<bool>> SaveBatch(List<SystemSettingBatchItemModel> items);
        Task<APIResults<bool>> ResetDefaults();
        Task<APIResults<SystemHealthModel>> GetSystemHealth();
        Task<APIResults<List<SystemSettingChangeLogModel>>> GetRecentChanges(int top = 10);
    }
}
