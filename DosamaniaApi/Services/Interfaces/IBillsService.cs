using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services.Interfaces;

/// <summary>
/// Orchestrates billing, payment settlement, and direct takeaway bill workflows.
/// </summary>
public interface IBillsService
{
    /// <summary>
    /// Retrieves bills optionally filtered by a single date or date range.
    /// </summary>
    /// <param name="date">Optional single date string (ISO/parseable).</param>
    /// <param name="startDate">Optional range start date string.</param>
    /// <param name="endDate">Optional range end date string.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>The matching bill DTOs ordered descending by creation time.</returns>
    Task<List<BillDto>> GetAllBillsAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a bill for an existing non-empty order and closes the order.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the created bill DTO.</returns>
    Task<ServiceResult<BillDto>> CreateBillAsync(int orderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an unpaid bill as paid and frees its associated dining table if applicable.
    /// </summary>
    /// <param name="billId">The bill identifier.</param>
    /// <param name="request">The payment details.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated bill DTO.</returns>
    Task<ServiceResult<BillDto>> PayBillAsync(int billId, PayBillRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the payment method (cash or upi) of an already paid bill.
    /// </summary>
    /// <param name="billId">The bill identifier.</param>
    /// <param name="request">The new payment method payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated bill DTO.</returns>
    Task<ServiceResult<BillDto>> UpdateBillPaymentMethodAsync(int billId, UpdateBillPaymentMethodRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an unpaid bill and reopens its associated order for captain editing.
    /// </summary>
    /// <param name="billId">The bill identifier.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the reopened order DTO.</returns>
    Task<ServiceResult<OrderDto>> SendBillToCaptainAsync(int billId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a closed takeaway order and its corresponding bill directly.
    /// </summary>
    /// <param name="request">The direct takeaway bill request payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the created takeaway bill DTO.</returns>
    Task<ServiceResult<BillDto>> CreateDirectTakeawayBillAsync(DirectTakeawayBillRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces items and customer metadata on an unpaid takeaway bill.
    /// </summary>
    /// <param name="billId">The takeaway bill identifier.</param>
    /// <param name="request">The updated takeaway items payload.</param>
    /// <param name="cancellationToken">Token used to cancel the asynchronous operation.</param>
    /// <returns>A service result containing the updated takeaway bill DTO.</returns>
    Task<ServiceResult<BillDto>> UpdateTakeawayBillItemsAsync(int billId, UpdateTakeawayBillItemsRequest request, CancellationToken cancellationToken = default);
}
