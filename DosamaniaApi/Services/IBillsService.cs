using DosamaniaApi.DTOs;

namespace DosamaniaApi.Services;

public interface IBillsService
{
    Task<List<BillDto>> GetAllBillsAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default);
    Task<ServiceResult<BillDto>> CreateBillAsync(int orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<BillDto>> PayBillAsync(int billId, PayBillRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDto>> SendBillToCaptainAsync(int billId, CancellationToken cancellationToken = default);
    Task<ServiceResult<BillDto>> CreateDirectTakeawayBillAsync(DirectTakeawayBillRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<BillDto>> UpdateTakeawayBillItemsAsync(int billId, UpdateTakeawayBillItemsRequest request, CancellationToken cancellationToken = default);
}
