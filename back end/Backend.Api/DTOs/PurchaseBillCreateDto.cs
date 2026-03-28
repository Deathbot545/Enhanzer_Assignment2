using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs;

public class PurchaseBillCreateDto
{
    [MaxLength(64)]
    public string? ClientRequestId { get; set; }

    public DateTime? CreatedAt { get; set; }

    [Required]
    [MinLength(1)]
    public List<PurchaseBillItemDto> Items { get; set; } = new();
}