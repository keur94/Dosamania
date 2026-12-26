namespace DosamaniaApi.Models;

public class DiningTable
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = "Free"; // Free, Occupied, Billing

    // Navigation
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
