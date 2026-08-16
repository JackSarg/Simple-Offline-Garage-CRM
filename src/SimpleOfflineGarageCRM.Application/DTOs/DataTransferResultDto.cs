namespace SimpleOfflineGarageCRM.Application.DTOs;

public sealed record DataTransferResultDto(
    int CustomerCount,
    int VehicleCount,
    int InvoiceCount,
    string FilePath);
