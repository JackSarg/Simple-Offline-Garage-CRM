using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface ISettingsService
{
    Task<BusinessSettingsDto> GetSettingsAsync();
    Task SaveSettingsAsync(BusinessSettingsDto dto);
}
