namespace Backend.Api.DTOs;

public class PurchaseBillViewDto
{
    public int Id { get; set; }
    public string? ClientRequestId { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public string SyncStatus { get; set; } = "Synced";
    public List<PurchaseBillItemViewDto> Items { get; set; } = new();
}