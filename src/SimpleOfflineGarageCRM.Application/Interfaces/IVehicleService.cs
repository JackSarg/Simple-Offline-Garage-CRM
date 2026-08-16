using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface IVehicleService
{
    Task<IReadOnlyList<VehicleDto>> GetAllAsync();
    Task<IReadOnlyList<VehicleDto>> GetByCustomerAsync(int customerId);
    Task<VehicleDto?> GetByRegistrationAsync(string registration);
    Task<IReadOnlyList<VehicleDto>> SearchAsync(string query);
    Task<VehicleDto> AddAsync(VehicleDto dto);
    Task UpdateAsync(VehicleDto dto);
    Task DeleteAsync(int id);
}
