using DosamaniaApi.Models;

namespace DosamaniaApi.Repositories.Interfaces;

/// <summary>
/// Encapsulates database access for UPI QR code scanners.
/// </summary>
public interface IUpiQrCodeRepository
{
    /// <summary>
    /// Retrieves all UPI QR codes ordered by selected status, active status, and identifier.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The list of UPI QR code entities.</returns>
    Task<List<UpiQrCode>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the currently active and selected UPI QR code.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The selected active QR code, or <c>null</c> if none is selected.</returns>
    Task<UpiQrCode?> GetSelectedActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a UPI QR code by its unique identifier.
    /// </summary>
    /// <param name="id">The QR code identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching QR code, or <c>null</c> if not found.</returns>
    Task<UpiQrCode?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a UPI QR code with the given name already exists.
    /// </summary>
    /// <param name="name">The scanner name.</param>
    /// <param name="excludingId">Optional identifier to exclude from the check.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if a duplicate exists; otherwise, <c>false</c>.</returns>
    Task<bool> NameExistsAsync(string name, int? excludingId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether there is currently an active and selected UPI QR code.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns><c>true</c> if one exists; otherwise, <c>false</c>.</returns>
    Task<bool> HasSelectedActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all QR codes currently marked as selected, optionally excluding a specific ID.
    /// </summary>
    /// <param name="excludingId">Optional identifier to exclude.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>Selected QR code entities.</returns>
    Task<List<UpiQrCode>> GetSelectedAsync(int? excludingId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new UPI QR code to the data context.
    /// </summary>
    /// <param name="qrCode">The QR code entity to add.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task AddAsync(UpiQrCode qrCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a UPI QR code entity for update.
    /// </summary>
    /// <param name="qrCode">The QR code entity to update.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task UpdateAsync(UpiQrCode qrCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a UPI QR code entity for deletion.
    /// </summary>
    /// <param name="qrCode">The QR code entity to remove.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    Task DeleteAsync(UpiQrCode qrCode, CancellationToken cancellationToken = default);
}
