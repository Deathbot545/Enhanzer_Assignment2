namespace Backend.Api.DTOs;

public class PurchaseBillSaveResultDto
{
    public int PurchaseBillId { get; set; }
    public decimal TotalAmount { get; set; }
    public bool WasDuplicate { get; set; }
    public string SyncStatus { get; set; } = "Synced";
}