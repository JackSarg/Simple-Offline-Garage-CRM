using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

public interface IDataBackupService
{
    Task<DataTransferResultDto> ExportAsync(string filePath, CancellationToken cancellationToken = default);
    Task<DataTransferResultDto> ImportAsync(string filePath, CancellationToken cancellationToken = default);
}
