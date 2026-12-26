namespace DosamaniaApi.Models;

public class Bill
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int? DiningTableId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal TotalAmount { get; set; }
    public bool IsPaid { get; set; }
    public string? PaymentMethod { get; set; } // cash, card, upi
    public decimal? AmountReceived { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Order Order { get; set; } = null!;
    public DiningTable? DiningTable { get; set; }
}
