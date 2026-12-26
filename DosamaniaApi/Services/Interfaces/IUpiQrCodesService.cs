using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Provides management and selection operations for UPI QR code payment scanners.
/// </summary>
public interface IUpiQrCodesService
{
    /// <summary>
    /// Retrieves all configured UPI QR codes ordered by selection and active status.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of UPI QR code DTOs.</returns>
    Task<List<UpiQrCodeDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the currently active and selected UPI QR code, if any.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The selected QR code DTO, or <c>null</c> if none is selected.</returns>
    Task<UpiQrCodeDto?> GetSelectedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new UPI QR code scanner entry.
    /// </summary>
    /// <param name="request">The creation payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the created QR code DTO.</returns>
    Task<ServiceResult<UpiQrCodeDto>> CreateAsync(CreateUpiQrCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing UPI QR code scanner entry.
    /// </summary>
    /// <param name="id">The QR code identifier.</param>
    /// <param name="request">The update payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated QR code DTO.</returns>
    Task<ServiceResult<UpiQrCodeDto>> UpdateAsync(int id, UpdateUpiQrCodeRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activates or deactivates a UPI QR code scanner.
    /// </summary>
    /// <param name="id">The QR code identifier.</param>
    /// <param name="isActive">Whether the scanner should be active.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated QR code DTO.</returns>
    Task<ServiceResult<UpiQrCodeDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an active UPI QR code scanner as the sole selected scanner for checkout.
    /// </summary>
    /// <param name="id">The QR code identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the selected QR code DTO.</returns>
    Task<ServiceResult<UpiQrCodeDto>> SelectAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a UPI QR code scanner entry.
    /// </summary>
    /// <param name="id">The QR code identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result indicating success or not-found.</returns>
    Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
