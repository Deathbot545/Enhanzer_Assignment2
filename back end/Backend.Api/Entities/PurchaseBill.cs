namespace Backend.Api.Entities;

public class PurchaseBill
{
    public int Id { get; set; }
    public string? ClientRequestId { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public ICollection<PurchaseBillItem> Items { get; set; } = new List<PurchaseBillItem>();
}