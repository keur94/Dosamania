using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class BillsService : IBillsService
{
    private readonly IBillRepository _billRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly ITableRepository _tableRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITableCleanupService _cleanupService;
    private readonly ITablesService _tablesService;
    private readonly IPosRealtimeNotifier _notifier;

    public BillsService(
        IBillRepository billRepository,
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        ITableRepository tableRepository,
        IUnitOfWork unitOfWork,
        ITableCleanupService cleanupService,
        ITablesService tablesService,
        IPosRealtimeNotifier notifier)
    {
        _billRepository = billRepository;
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _tableRepository = tableRepository;
        _unitOfWork = unitOfWork;
        _cleanupService = cleanupService;
        _tablesService = tablesService;
        _notifier = notifier;
    }

    public async Task<List<BillDto>> GetAllBillsAsync(string? date, string? startDate, string? endDate, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        DateTime? start = null;
        DateTime? end = null;

        if (!string.IsNullOrEmpty(startDate) && DateTime.TryParse(startDate, out var parsedStartDate))
        {
            start = parsedStartDate.Date;
            end = (!string.IsNullOrEmpty(endDate) && DateTime.TryParse(endDate, out var parsedEndDate))
                ? parsedEndDate.Date.AddDays(1)
                : start.Value.AddDays(1);
        }
        else if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out var parsedDate))
        {
            start = parsedDate.Date;
            end = start.Value.AddDays(1);
        }

        var bills = await _billRepository.GetAllWithDetailsAsync(start, end, cancellationToken);
        return bills.Select(b => b.ToDto()).ToList();
    }

    public async Task<ServiceResult<BillDto>> CreateBillAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order == null)
        {
            return ServiceResult<BillDto>.NotFound("Order not found.");
        }

        if (order.Bill != null)
        {
            return ServiceResult<BillDto>.Failure("Bill already exists for this order.");
        }

        if (!order.OrderItems.Any())
        {
            return ServiceResult<BillDto>.Failure("Cannot create bill for empty order.");
        }

        var subtotal = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);
        var tax = 0m;
        var total = subtotal;

        var bill = new Bill
        {
            OrderId = orderId,
            DiningTableId = order.DiningTableId,
            Subtotal = subtotal,
            Tax = tax,
            TotalAmount = total,
            CreatedAt = DateTime.UtcNow
        };

        await _billRepository.AddAsync(bill, cancellationToken);

        order.Status = "Closed";
        order.UpdatedAt = DateTime.UtcNow;

        if (order.DiningTableId.HasValue)
        {
            var table = await _tableRepository.GetByIdAsync(order.DiningTableId.Value, cancellationToken);
            if (table != null)
            {
                if (table.Name.Contains("(Reopened"))
                {
                    table.Status = "Closed";
                }
                else if (table.Status == "Billing")
                {
                    table.Status = "Free";
                }
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var tableName = order.DiningTable?.Name ?? "Takeaway";
        await _notifier.NotifyAsync("BillCreated", orderId: bill.OrderId, billId: bill.Id, diningTableId: bill.DiningTableId, tableName: tableName, cancellationToken: cancellationToken);

        return ServiceResult<BillDto>.Success(new BillDto
        {
            Id = bill.Id,
            OrderId = bill.OrderId,
            DiningTableId = bill.DiningTableId,
            TableName = tableName,
            CustomerName = order.CustomerName,
            Subtotal = bill.Subtotal,
            Tax = bill.Tax,
            TotalAmount = bill.TotalAmount,
            CreatedAt = bill.CreatedAt
        });
    }

    public async Task<ServiceResult<BillDto>> PayBillAsync(int billId, PayBillRequest request, CancellationToken cancellationToken = default)
    {
        var bill = await _billRepository.GetByIdAsync(billId, includeFullOrderDetails: false, cancellationToken);
        if (bill == null)
        {
            return ServiceResult<BillDto>.NotFound();
        }

        if (bill.IsPaid)
        {
            return ServiceResult<BillDto>.Failure("Bill is already paid.");
        }

        bill.IsPaid = true;
        bill.PaymentMethod = request.PaymentMethod;
        bill.AmountReceived = request.AmountReceived;
        bill.PaidAt = DateTime.UtcNow;

        if (bill.DiningTableId.HasValue)
        {
            var table = await _tableRepository.GetByIdAsync(bill.DiningTableId.Value, cancellationToken);
            if (table != null)
            {
                table.Status = table.Name.Contains("(Reopened") ? "Closed" : "Free";
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var tableName = bill.DiningTable?.Name ?? "Takeaway";
        await _notifier.NotifyAsync("BillPaid", orderId: bill.OrderId, billId: bill.Id, diningTableId: bill.DiningTableId, tableName: tableName, cancellationToken: cancellationToken);

        return ServiceResult<BillDto>.Success(new BillDto
        {
            Id = bill.Id,
            OrderId = bill.OrderId,
            DiningTableId = bill.DiningTableId,
            TableName = tableName,
            CustomerName = bill.Order?.CustomerName,
            Subtotal = bill.Subtotal,
            Tax = bill.Tax,
            TotalAmount = bill.TotalAmount,
            IsPaid = bill.IsPaid,
            PaymentMethod = bill.PaymentMethod,
            AmountReceived = bill.AmountReceived,
            PaidAt = bill.PaidAt,
            CreatedAt = bill.CreatedAt
        });
    }

    public async Task<ServiceResult<BillDto>> UpdateBillPaymentMethodAsync(int billId, UpdateBillPaymentMethodRequest request, CancellationToken cancellationToken = default)
    {
        var bill = await _billRepository.GetByIdAsync(billId, includeFullOrderDetails: false, cancellationToken);
        if (bill == null)
        {
            return ServiceResult<BillDto>.NotFound("Bill not found.");
        }

        if (!bill.IsPaid)
        {
            return ServiceResult<BillDto>.Failure("Payment method can only be edited for paid bills.");
        }

        var normalizedMethod = request.PaymentMethod?.Trim().ToLowerInvariant();
        if (normalizedMethod != "cash" && normalizedMethod != "upi")
        {
            return ServiceResult<BillDto>.Failure("Payment method must be 'cash' or 'upi'.");
        }

        var tableName = bill.DiningTable?.Name ?? "Takeaway";

        if (!string.Equals(bill.PaymentMethod, normalizedMethod, StringComparison.OrdinalIgnoreCase))
        {
            bill.PaymentMethod = normalizedMethod;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _notifier.NotifyAsync("BillPaid", orderId: bill.OrderId, billId: bill.Id, diningTableId: bill.DiningTableId, tableName: tableName, cancellationToken: cancellationToken);
        }

        return ServiceResult<BillDto>.Success(new BillDto
        {
            Id = bill.Id,
            OrderId = bill.OrderId,
            DiningTableId = bill.DiningTableId,
            TableName = tableName,
            CustomerName = bill.Order?.CustomerName,
            Subtotal = bill.Subtotal,
            Tax = bill.Tax,
            TotalAmount = bill.TotalAmount,
            IsPaid = bill.IsPaid,
            PaymentMethod = bill.PaymentMethod,
            AmountReceived = bill.AmountReceived,
            PaidAt = bill.PaidAt,
            CreatedAt = bill.CreatedAt
        });
    }

    public async Task<ServiceResult<OrderDto>> SendBillToCaptainAsync(int billId, CancellationToken cancellationToken = default)
    {
        var bill = await _billRepository.GetByIdAsync(billId, includeFullOrderDetails: true, cancellationToken);
        if (bill == null)
        {
            return ServiceResult<OrderDto>.NotFound("Bill not found.");
        }

        if (bill.IsPaid)
        {
            return ServiceResult<OrderDto>.Failure("Cannot reopen a bill that has already been paid.");
        }

        var order = bill.Order;
        if (order == null)
        {
            return ServiceResult<OrderDto>.NotFound("Associated order not found.");
        }

        if (order.DiningTableId.HasValue)
        {
            var originalTable = await _tableRepository.GetByIdAsync(order.DiningTableId.Value, cancellationToken);
            if (originalTable != null)
            {
                await _tablesService.AllocateTableForReopenedOrderAsync(originalTable, order, cancellationToken);
            }
        }

        await _billRepository.DeleteAsync(bill, cancellationToken);

        order.Status = "Open";
        order.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _orderRepository.LoadDiningTableAsync(order, cancellationToken);

        var dto = order.ToDto();
        await _notifier.NotifyAsync("OrderSentToCaptain", orderId: dto.Id, billId: billId, diningTableId: dto.DiningTableId, tableName: dto.TableName, cancellationToken: cancellationToken);

        return ServiceResult<OrderDto>.Success(dto);
    }

    public async Task<ServiceResult<BillDto>> CreateDirectTakeawayBillAsync(DirectTakeawayBillRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Items == null || !request.Items.Any())
        {
            return ServiceResult<BillDto>.Failure("Cannot create a bill with no items.");
        }

        var products = await _productRepository.GetByIdsMapAsync(request.Items.Select(i => i.ProductId), cancellationToken);

        var order = new Order
        {
            DiningTableId = null,
            CustomerName = NormalizeCustomerName(request.CustomerName),
            Status = "Closed",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var subtotal = PopulateTakeawayOrderItems(order, request.Items, products);

        if (!order.OrderItems.Any())
        {
            return ServiceResult<BillDto>.Failure("No valid menu products were found in the order.");
        }

        await _orderRepository.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        bool isPaid = request.IsPaid ?? (!string.Equals(request.PaymentMethod, "unpaid", StringComparison.OrdinalIgnoreCase));
        var finalReceived = isPaid ? (request.AmountReceived ?? subtotal) : (decimal?)null;

        var bill = new Bill
        {
            OrderId = order.Id,
            DiningTableId = null,
            Subtotal = subtotal,
            Tax = 0m,
            TotalAmount = subtotal,
            IsPaid = isPaid,
            PaymentMethod = isPaid ? (string.IsNullOrWhiteSpace(request.PaymentMethod) ? "cash" : request.PaymentMethod.ToLower()) : null,
            AmountReceived = finalReceived,
            PaidAt = isPaid ? DateTime.UtcNow : null,
            CreatedAt = DateTime.UtcNow
        };

        await _billRepository.AddAsync(bill, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.NotifyAsync("DirectTakeawayBillCreated", orderId: order.Id, billId: bill.Id, diningTableId: null, tableName: "Takeaway", cancellationToken: cancellationToken);

        return ServiceResult<BillDto>.Success(BuildTakeawayBillDto(bill, order, products));
    }

    public async Task<ServiceResult<BillDto>> UpdateTakeawayBillItemsAsync(int billId, UpdateTakeawayBillItemsRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Items == null || !request.Items.Any())
        {
            return ServiceResult<BillDto>.Failure("Takeaway order must have at least one item.");
        }

        var bill = await _billRepository.GetByIdWithOrderItemsAsync(billId, cancellationToken);
        if (bill == null)
        {
            return ServiceResult<BillDto>.NotFound("Bill not found.");
        }

        if (bill.IsPaid)
        {
            return ServiceResult<BillDto>.Failure("Cannot edit a bill that has already been paid.");
        }

        if (bill.DiningTableId.HasValue)
        {
            return ServiceResult<BillDto>.Failure("Only takeaway bills can be edited directly here.");
        }

        var products = await _productRepository.GetByIdsMapAsync(request.Items.Select(i => i.ProductId), cancellationToken);
        var order = bill.Order;

        var existingItems = order.OrderItems.ToList();
        await _orderRepository.DeleteItemsRangeAsync(existingItems, cancellationToken);
        order.OrderItems.Clear();

        var subtotal = PopulateTakeawayOrderItems(order, request.Items, products);
        if (!order.OrderItems.Any())
        {
            return ServiceResult<BillDto>.Failure("No valid menu products were found in the order.");
        }

        order.CustomerName = NormalizeCustomerName(request.CustomerName);
        order.UpdatedAt = DateTime.UtcNow;

        bill.Subtotal = subtotal;
        bill.TotalAmount = subtotal;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.NotifyAsync("TakeawayBillUpdated", orderId: order.Id, billId: bill.Id, diningTableId: null, tableName: "Takeaway", cancellationToken: cancellationToken);

        return ServiceResult<BillDto>.Success(BuildTakeawayBillDto(bill, order, products));
    }

    private static string? NormalizeCustomerName(string? customerName)
    {
        return string.IsNullOrWhiteSpace(customerName) ? null : customerName.Trim();
    }

    private static decimal PopulateTakeawayOrderItems(Order order, IEnumerable<DirectBillItemRequest> items, Dictionary<int, Product> products)
    {
        decimal subtotal = 0m;
        foreach (var itemReq in items)
        {
            if (!products.TryGetValue(itemReq.ProductId, out var product))
            {
                continue;
            }

            var qty = itemReq.Quantity > 0 ? itemReq.Quantity : 1;
            subtotal += qty * product.Price;

            order.OrderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = qty,
                UnitPrice = product.Price,
                Note = itemReq.Note,
                IsParcel = true,
                CreatedAt = DateTime.UtcNow
            });
        }
        return subtotal;
    }

    private static BillDto BuildTakeawayBillDto(Bill bill, Order order, Dictionary<int, Product> products)
    {
        return new BillDto
        {
            Id = bill.Id,
            OrderId = bill.OrderId,
            DiningTableId = null,
            TableName = "Takeaway",
            CustomerName = order.CustomerName,
            Subtotal = bill.Subtotal,
            Tax = bill.Tax,
            TotalAmount = bill.TotalAmount,
            IsPaid = bill.IsPaid,
            PaymentMethod = bill.PaymentMethod,
            AmountReceived = bill.AmountReceived,
            PaidAt = bill.PaidAt,
            CreatedAt = bill.CreatedAt,
            Items = order.OrderItems
                .OrderBy(oi => oi.Id)
                .Select(oi =>
                {
                    Product? prod = null;
                    if (oi.ProductId.HasValue)
                    {
                        products.TryGetValue(oi.ProductId.Value, out prod);
                    }
                    return new OrderItemDto
                    {
                        Id = oi.Id,
                        ProductId = oi.ProductId,
                        IsCustom = oi.ProductId == null,
                        ProductName = !string.IsNullOrWhiteSpace(oi.CustomName) ? oi.CustomName : (prod?.Name ?? string.Empty),
                        CategoryName = oi.ProductId == null ? "CUSTOM" : (prod?.Category?.Name ?? string.Empty),
                        Quantity = oi.Quantity,
                        UnitPrice = oi.UnitPrice,
                        LineTotal = oi.Quantity * oi.UnitPrice,
                        Note = oi.Note,
                        IsParcel = true
                    };
                }).ToList()
        };
    }
}
