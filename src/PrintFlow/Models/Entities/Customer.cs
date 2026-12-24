namespace PrintFlow.Models.Entities;

public class Customer
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<Order> Orders { get; set; } = [];
}
