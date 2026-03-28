using Backend.Api.DTOs;
using Backend.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/purchase-bill")]
public class PurchaseBillController : ControllerBase
{
    private readonly IPurchaseBillService _purchaseBillService;

    public PurchaseBillController(IPurchaseBillService purchaseBillService)
    {
        _purchaseBillService = purchaseBillService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] PurchaseBillCreateDto request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _purchaseBillService.CreatePurchaseBillAsync(request, cancellationToken);
            return Ok(new
            {
                message = result.WasDuplicate ? "Duplicate request detected; returning existing purchase bill." : "Purchase bill created successfully.",
                purchaseBillId = result.PurchaseBillId,
                totalAmount = result.TotalAmount,
                syncStatus = result.SyncStatus,
                wasDuplicate = result.WasDuplicate
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var bill = await _purchaseBillService.GetPurchaseBillByIdAsync(id, cancellationToken);
        return bill is null ? NotFound(new { message = "Purchase bill not found." }) : Ok(bill);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] PurchaseBillCreateDto request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _purchaseBillService.UpdatePurchaseBillAsync(id, request, cancellationToken);
            if (result is null)
            {
                return NotFound(new { message = "Purchase bill not found." });
            }

            return Ok(new
            {
                message = "Purchase bill updated successfully.",
                purchaseBillId = result.PurchaseBillId,
                totalAmount = result.TotalAmount,
                syncStatus = result.SyncStatus
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> ExportPdf(int id, CancellationToken cancellationToken)
    {
        var pdfBytes = await _purchaseBillService.GeneratePurchaseBillPdfAsync(id, cancellationToken);
        if (pdfBytes is null)
        {
            return NotFound(new { message = "Purchase bill not found." });
        }

        return File(pdfBytes, "application/pdf", $"purchase-bill-{id}.pdf");
    }
}