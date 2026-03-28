using Backend.Api.DTOs;

namespace Backend.Api.Services;

public interface IPurchaseBillService
{
    Task<PurchaseBillSaveResultDto> CreatePurchaseBillAsync(
        PurchaseBillCreateDto purchaseBillCreateDto,
        CancellationToken cancellationToken = default);

    Task<PurchaseBillViewDto?> GetPurchaseBillByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<PurchaseBillSaveResultDto?> UpdatePurchaseBillAsync(
        int id,
        PurchaseBillCreateDto purchaseBillCreateDto,
        CancellationToken cancellationToken = default);

    Task<byte[]?> GeneratePurchaseBillPdfAsync(int id, CancellationToken cancellationToken = default);
}