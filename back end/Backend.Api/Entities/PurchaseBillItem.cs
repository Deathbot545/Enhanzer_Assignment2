namespace Backend.Api.Entities;

public class PurchaseBillItem
{
    public int Id { get; set; }
    public int PurchaseBillId { get; set; }
    public int ItemId { get; set; }
    public int LocationId { get; set; }
    public decimal Cost { get; set; }
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
    public decimal DiscountPercentage { get; set; }

    public PurchaseBill PurchaseBill { get; set; } = null!;
    public Item Item { get; set; } = null!;
    public Location Location { get; set; } = null!;
}