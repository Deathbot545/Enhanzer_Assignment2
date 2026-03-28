using Backend.Api.Entities;

namespace Backend.Api.Repositories;

public interface IPurchaseBillRepository
{
    Task<PurchaseBill> CreateAsync(PurchaseBill purchaseBill, CancellationToken cancellationToken = default);
    Task<PurchaseBill?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<PurchaseBill?> GetByClientRequestIdAsync(string clientRequestId, CancellationToken cancellationToken = default);
    Task<PurchaseBill?> UpdateAsync(int id, PurchaseBill updatedBill, CancellationToken cancellationToken = default);
}