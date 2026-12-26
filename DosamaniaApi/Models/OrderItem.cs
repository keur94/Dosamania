namespace DosamaniaApi.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int? ProductId { get; set; }
    public string? CustomName { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; } // Price snapshot at time of ordering
    public string? Note { get; set; }
    public bool IsParcel { get; set; } = false; // true = packed for takeaway
    public int DeliveredQuantity { get; set; } = 0; // Number of items delivered/served to table
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Order Order { get; set; } = null!;
    public Product? Product { get; set; }
}
