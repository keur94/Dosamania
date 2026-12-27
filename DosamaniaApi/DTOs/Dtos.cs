namespace DosamaniaApi.DTOs;

// --- Request DTOs ---

public class CreateOrderRequest
{
    public int? DiningTableId { get; set; }
}

public class AddOrderItemRequest
{
    public int? ProductId { get; set; }
    public string? CustomName { get; set; }
    public decimal? CustomPrice { get; set; }
    public int Quantity { get; set; } = 1;
    public string? Note { get; set; }
    public bool IsParcel { get; set; } = false;
}

public class UpdateOrderItemRequest
{
    public int Quantity { get; set; }
    public string? Note { get; set; }
    public bool? IsParcel { get; set; }
    public int? DeliveredQuantity { get; set; }
}

public class PayBillRequest
{
    public decimal AmountReceived { get; set; }
    public string PaymentMethod { get; set; } = "cash";
}

public class UpdateBillPaymentMethodRequest
{
    public string PaymentMethod { get; set; } = string.Empty;
}

public class DirectBillItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
    public string? Note { get; set; }
}

public class DirectTakeawayBillRequest
{
    public List<DirectBillItemRequest> Items { get; set; } = new();
    public string? CustomerName { get; set; }
    public decimal? AmountReceived { get; set; }
    public string PaymentMethod { get; set; } = "cash";
    public bool? IsPaid { get; set; }
}

public class UpdateTakeawayBillItemsRequest
{
    public List<DirectBillItemRequest> Items { get; set; } = new();
    public string? CustomerName { get; set; }
}

public class CreateExpenseRequest
{
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime? Date { get; set; }
}

public class CreateCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; } = 0;
}

public class UpdateCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; } = 0;
}

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public string? ImageUrl { get; set; }
}

public class UpdateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}

// --- Response DTOs ---

public class TableDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Free";
    public int? ActiveOrderId { get; set; }
    public int ActiveItemCount { get; set; }
    public decimal ActiveTotal { get; set; }
    public DateTime? StartedAt { get; set; }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public int ProductCount { get; set; }
}

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}

public class OrderDto
{
    public int Id { get; set; }
    public int? DiningTableId { get; set; }
    public string? TableName { get; set; }
    public string? CustomerName { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
}

public class OrderItemDto
{
    public int Id { get; set; }
    public int? ProductId { get; set; }
    public bool IsCustom { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int DeliveredQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public string? Note { get; set; }
    public bool IsParcel { get; set; }
}

public class BillDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int? DiningTableId { get; set; }
    public string? TableName { get; set; }
    public string? CustomerName { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal TotalAmount { get; set; }
    public bool IsPaid { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? AmountReceived { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class ExpenseDto
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
}

public class DailySummaryDto
{
    public DateTime Date { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CashRevenue { get; set; }
    public decimal UpiRevenue { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetProfit { get; set; }
    public int TotalOrders { get; set; }
    public int TotalBills { get; set; }
    public int PaidBills { get; set; }
    public int UnpaidBills { get; set; }
    public decimal AverageOrderValue { get; set; }
    public List<TopDishDto> TopDishes { get; set; } = new();
    public List<CategoryRevenueDto> CategoryBreakdown { get; set; } = new();
    public List<HourlyOrderDto> HourlyOrders { get; set; } = new();
}

public class TopDishDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int TotalQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
    public int DineInQuantity { get; set; }
    public int ParcelQuantity { get; set; }
}

public class CategoryRevenueDto
{
    public string CategoryName { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int ItemCount { get; set; }
}

public class HourlyOrderDto
{
    public int Hour { get; set; }
    public int OrderCount { get; set; }
    public decimal Revenue { get; set; }
}

public class DateRangeReportDto
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CashRevenue { get; set; }
    public decimal UpiRevenue { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetProfit { get; set; }

    public decimal DineInRevenue { get; set; }
    public int DineInOrdersCount { get; set; }
    public int DineInBillsCount { get; set; }

    public decimal TakeawayRevenue { get; set; }
    public int TakeawayOrdersCount { get; set; }
    public int TakeawayBillsCount { get; set; }

    public int TotalBillsCount { get; set; }
    public int PaidBillsCount { get; set; }
    public int UnpaidBillsCount { get; set; }

    public List<DailyBreakdownDto> DailyBreakdown { get; set; } = new();
    public List<TopDishDto> TopTrendingDishes { get; set; } = new();
    public List<CategoryRevenueDto> CategoryBreakdown { get; set; } = new();
    public List<ExpenseDto> Expenses { get; set; } = new();
}

public class DailyBreakdownDto
{
    public DateTime Date { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal DineInRevenue { get; set; }
    public decimal TakeawayRevenue { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetProfit { get; set; }
    public int TotalBills { get; set; }
    public int TotalOrders { get; set; }
}

public class ResetTransactionsResultDto
{
    public string Message { get; set; } = string.Empty;
    public ClearedCountsDto Cleared { get; set; } = new();
}

public class ClearedCountsDto
{
    public int BillsCount { get; set; }
    public int OrdersCount { get; set; }
    public int OrderItemsCount { get; set; }
    public int ExpensesCount { get; set; }
    public int ExtraTablesRemoved { get; set; }
    public int TablesResetCount { get; set; }
}

public record PosSyncEvent(
    string EventType,
    int? OrderId = null,
    int? BillId = null,
    int? DiningTableId = null,
    string? TableName = null,
    string? OriginConnectionId = null,
    DateTime OccurredAtUtc = default
);

// --- UPI QR Code DTOs ---

public class UpiQrCodeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSelected { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateUpiQrCodeRequest
{
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsSelected { get; set; } = false;
}

public class UpdateUpiQrCodeRequest
{
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool? IsSelected { get; set; }
}

public class SetUpiQrActiveRequest
{
    public bool IsActive { get; set; }
}
