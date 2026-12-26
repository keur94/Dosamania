using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IUpiQrCodesService
{
    Task<List<UpiQrCodeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UpiQrCodeDto?> GetSelectedAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<UpiQrCodeDto>> CreateAsync(CreateUpiQrCodeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<UpiQrCodeDto>> UpdateAsync(int id, UpdateUpiQrCodeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<UpiQrCodeDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task<ServiceResult<UpiQrCodeDto>> SelectAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
