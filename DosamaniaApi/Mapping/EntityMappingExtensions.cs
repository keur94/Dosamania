using DosamaniaApi.DTOs;
using DosamaniaApi.Models;

namespace DosamaniaApi.Mapping;

public static class EntityMappingExtensions
{
    public static OrderItemDto ToDto(this OrderItem item)
    {
        var isCustom = item.ProductId == null;
        return new OrderItemDto
        {
            Id = item.Id,
            ProductId = item.ProductId,
            IsCustom = isCustom,
            ProductName = !string.IsNullOrWhiteSpace(item.CustomName) ? item.CustomName : (item.Product?.Name ?? string.Empty),
            CategoryName = isCustom ? "CUSTOM" : (item.Product?.Category?.Name ?? string.Empty),
            Quantity = item.Quantity,
            DeliveredQuantity = item.DeliveredQuantity,
            UnitPrice = item.UnitPrice,
            LineTotal = item.Quantity * item.UnitPrice,
            Note = item.Note,
            IsParcel = item.IsParcel
        };
    }

    public static OrderDto ToDto(this Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            DiningTableId = order.DiningTableId,
            TableName = order.DiningTable?.Name ?? "Takeaway",
            CustomerName = order.CustomerName,
            Status = order.Status,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            Items = order.OrderItems
                .OrderBy(oi => oi.Id)
                .Select(oi => oi.ToDto())
                .ToList(),
            Subtotal = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice)
        };
    }

    public static BillDto ToDto(this Bill bill)
    {
        return new BillDto
        {
            Id = bill.Id,
            OrderId = bill.OrderId,
            DiningTableId = bill.DiningTableId,
            TableName = bill.DiningTable?.Name ?? "Takeaway",
            CustomerName = bill.Order?.CustomerName,
            Subtotal = bill.Subtotal,
            Tax = bill.Tax,
            TotalAmount = bill.TotalAmount,
            IsPaid = bill.IsPaid,
            PaymentMethod = bill.PaymentMethod,
            AmountReceived = bill.AmountReceived,
            PaidAt = bill.PaidAt,
            CreatedAt = bill.CreatedAt,
            Items = bill.Order?.OrderItems
                .OrderBy(oi => oi.Id)
                .Select(oi => oi.ToDto())
                .ToList() ?? new List<OrderItemDto>()
        };
    }

    public static CategoryDto ToDto(this Category category, int? activeProductCount = null)
    {
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            SortOrder = category.SortOrder,
            ProductCount = activeProductCount ?? category.Products.Count(p => p.IsActive)
        };
    }

    public static ProductDto ToDto(this Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? string.Empty,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive
        };
    }

    public static ExpenseDto ToDto(this Expense expense)
    {
        return new ExpenseDto
        {
            Id = expense.Id,
            Description = expense.Description,
            Amount = expense.Amount,
            Date = expense.Date
        };
    }

    public static UpiQrCodeDto ToDto(this UpiQrCode qr)
    {
        return new UpiQrCodeDto
        {
            Id = qr.Id,
            Name = qr.Name,
            ImageUrl = qr.ImageUrl,
            IsActive = qr.IsActive,
            IsSelected = qr.IsSelected,
            CreatedAt = qr.CreatedAt,
            UpdatedAt = qr.UpdatedAt
        };
    }
}
