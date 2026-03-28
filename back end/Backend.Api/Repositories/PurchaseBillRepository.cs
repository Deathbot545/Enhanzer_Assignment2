using Backend.Api.Data;
using Backend.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.Repositories;

public class PurchaseBillRepository : IPurchaseBillRepository
{
    private readonly AppDbContext _dbContext;

    public PurchaseBillRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PurchaseBill> CreateAsync(PurchaseBill purchaseBill, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await _dbContext.PurchaseBills.AddAsync(purchaseBill, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return purchaseBill;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<PurchaseBill?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PurchaseBills
            .Include(x => x.Items)
                .ThenInclude(x => x.Item)
            .Include(x => x.Items)
                .ThenInclude(x => x.Location)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<PurchaseBill?> GetByClientRequestIdAsync(string clientRequestId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PurchaseBills
            .Include(x => x.Items)
                .ThenInclude(x => x.Item)
            .Include(x => x.Items)
                .ThenInclude(x => x.Location)
            .FirstOrDefaultAsync(x => x.ClientRequestId == clientRequestId, cancellationToken);
    }

    public async Task<PurchaseBill?> UpdateAsync(int id, PurchaseBill updatedBill, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var existing = await _dbContext.PurchaseBills
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (existing is null)
            {
                return null;
            }

            existing.CreatedAt = updatedBill.CreatedAt;
            existing.TotalAmount = updatedBill.TotalAmount;

            if (!string.IsNullOrWhiteSpace(updatedBill.ClientRequestId))
            {
                existing.ClientRequestId = updatedBill.ClientRequestId.Trim();
            }

            _dbContext.PurchaseBillItems.RemoveRange(existing.Items);

            existing.Items = updatedBill.Items.Select(x => new PurchaseBillItem
            {
                ItemId = x.ItemId,
                LocationId = x.LocationId,
                Cost = x.Cost,
                Price = x.Price,
                Quantity = x.Quantity,
                DiscountPercentage = x.DiscountPercentage
            }).ToList();

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return existing;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}