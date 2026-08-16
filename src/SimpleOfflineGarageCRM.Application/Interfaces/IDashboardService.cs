using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetStatsAsync();
}
