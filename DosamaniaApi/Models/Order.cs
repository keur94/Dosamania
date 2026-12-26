namespace DosamaniaApi.Models;

public class Order
{
    public int Id { get; set; }
    public int? DiningTableId { get; set; } // null = takeaway
    public string? CustomerName { get; set; }
    public string Status { get; set; } = "Open"; // Open, Completed, Closed
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation
    public DiningTable? DiningTable { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public Bill? Bill { get; set; }
}
