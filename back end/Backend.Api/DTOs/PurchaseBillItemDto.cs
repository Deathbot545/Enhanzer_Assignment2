using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs;

public class PurchaseBillItemDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int ItemId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int LocationId { get; set; }

    [Range(0, 999999999.99)]
    public decimal Cost { get; set; }

    [Range(0, 999999999.99)]
    public decimal Price { get; set; }

    [Range(0.01, 999999999.99)]
    public decimal Quantity { get; set; }

    [Range(0, 100)]
    public decimal DiscountPercentage { get; set; }
}