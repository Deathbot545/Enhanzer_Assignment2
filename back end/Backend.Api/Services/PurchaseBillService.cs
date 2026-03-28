using Backend.Api.DTOs;
using Backend.Api.Entities;
using Backend.Api.Repositories;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text.Json;

namespace Backend.Api.Services;

public class PurchaseBillService : IPurchaseBillService
{
    private readonly IPurchaseBillRepository _purchaseBillRepository;
    private readonly IItemRepository _itemRepository;
    private readonly ILocationRepository _locationRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public PurchaseBillService(
        IPurchaseBillRepository purchaseBillRepository,
        IItemRepository itemRepository,
        ILocationRepository locationRepository,
        IAuditLogRepository auditLogRepository)
    {
        _purchaseBillRepository = purchaseBillRepository;
        _itemRepository = itemRepository;
        _locationRepository = locationRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<PurchaseBillSaveResultDto> CreatePurchaseBillAsync(
        PurchaseBillCreateDto purchaseBillCreateDto,
        CancellationToken cancellationToken = default)
    {
        await ValidatePurchaseBillInputAsync(purchaseBillCreateDto, cancellationToken);

        var normalizedRequestId = NormalizeClientRequestId(purchaseBillCreateDto.ClientRequestId);
        if (!string.IsNullOrWhiteSpace(normalizedRequestId))
        {
            var existing = await _purchaseBillRepository.GetByClientRequestIdAsync(normalizedRequestId, cancellationToken);
            if (existing is not null)
            {
                return new PurchaseBillSaveResultDto
                {
                    PurchaseBillId = existing.Id,
                    TotalAmount = existing.TotalAmount,
                    WasDuplicate = true,
                    SyncStatus = "Synced"
                };
            }
        }

        var purchaseBill = BuildPurchaseBill(purchaseBillCreateDto, normalizedRequestId);
        var saved = await _purchaseBillRepository.CreateAsync(purchaseBill, cancellationToken);

        var savedWithDetails = await _purchaseBillRepository.GetByIdWithDetailsAsync(saved.Id, cancellationToken);
        if (savedWithDetails is not null)
        {
            await WriteAuditLogAsync(
                action: "Create",
                oldValue: null,
                newValue: JsonSerializer.Serialize(MapToViewDto(savedWithDetails)),
                cancellationToken: cancellationToken);
        }

        return new PurchaseBillSaveResultDto
        {
            PurchaseBillId = saved.Id,
            TotalAmount = saved.TotalAmount,
            WasDuplicate = false,
            SyncStatus = "Synced"
        };
    }

    public async Task<PurchaseBillViewDto?> GetPurchaseBillByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var bill = await _purchaseBillRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        return bill is null ? null : MapToViewDto(bill);
    }

    public async Task<PurchaseBillSaveResultDto?> UpdatePurchaseBillAsync(
        int id,
        PurchaseBillCreateDto purchaseBillCreateDto,
        CancellationToken cancellationToken = default)
    {
        await ValidatePurchaseBillInputAsync(purchaseBillCreateDto, cancellationToken);

        var oldEntity = await _purchaseBillRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        var oldValue = oldEntity is null ? null : JsonSerializer.Serialize(MapToViewDto(oldEntity));

        var updatedEntity = BuildPurchaseBill(purchaseBillCreateDto, NormalizeClientRequestId(purchaseBillCreateDto.ClientRequestId));
        var updated = await _purchaseBillRepository.UpdateAsync(id, updatedEntity, cancellationToken);

        if (updated is null)
        {
            return null;
        }

        var updatedWithDetails = await _purchaseBillRepository.GetByIdWithDetailsAsync(updated.Id, cancellationToken);
        var newValue = updatedWithDetails is null ? null : JsonSerializer.Serialize(MapToViewDto(updatedWithDetails));
        await WriteAuditLogAsync(
            action: "Update",
            oldValue: oldValue,
            newValue: newValue,
            cancellationToken: cancellationToken);

        return new PurchaseBillSaveResultDto
        {
            PurchaseBillId = updated.Id,
            TotalAmount = updated.TotalAmount,
            WasDuplicate = false,
            SyncStatus = "Synced"
        };
    }

    public async Task<byte[]?> GeneratePurchaseBillPdfAsync(int id, CancellationToken cancellationToken = default)
    {
        var bill = await _purchaseBillRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (bill is null)
        {
            return null;
        }

        var view = MapToViewDto(bill);
        QuestPDF.Settings.License = LicenseType.Community;

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(25);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(column =>
                {
                    column.Item().Text($"Purchase Bill #{view.Id}").Bold().FontSize(18);
                    column.Item().Text($"Created At: {view.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                    column.Item().Text($"Client Request Id: {view.ClientRequestId ?? "N/A"}");
                });

                page.Content().PaddingVertical(12).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn();
                        cols.RelativeColumn();
                        cols.RelativeColumn();
                        cols.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Item").Bold();
                        header.Cell().Text("Location").Bold();
                        header.Cell().AlignRight().Text("Price").Bold();
                        header.Cell().AlignRight().Text("Qty").Bold();
                        header.Cell().AlignRight().Text("Discount %").Bold();
                        header.Cell().AlignRight().Text("Line Total").Bold();
                    });

                    foreach (var item in view.Items)
                    {
                        table.Cell().Text(item.ItemName);
                        table.Cell().Text($"{item.LocationCode} - {item.LocationName}");
                        table.Cell().AlignRight().Text(item.Price.ToString("0.00"));
                        table.Cell().AlignRight().Text(item.Quantity.ToString("0.##"));
                        table.Cell().AlignRight().Text(item.DiscountPercentage.ToString("0.##"));
                        table.Cell().AlignRight().Text(item.LineTotal.ToString("0.00"));
                    }
                });

                page.Footer().AlignRight().Text($"Total Amount: {view.TotalAmount:0.00}").Bold().FontSize(12);
            });
        }).GeneratePdf();

        return pdfBytes;
    }

    private static string? NormalizeClientRequestId(string? clientRequestId)
    {
        var normalized = clientRequestId?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    private async Task ValidatePurchaseBillInputAsync(
        PurchaseBillCreateDto purchaseBillCreateDto,
        CancellationToken cancellationToken)
    {
        if (purchaseBillCreateDto.Items.Count == 0)
        {
            throw new ArgumentException("Purchase bill must contain at least one item.");
        }

        var items = await _itemRepository.GetAllAsync(cancellationToken);
        var itemIdSet = items.Select(x => x.Id).ToHashSet();

        var locations = await _locationRepository.GetAllAsync(cancellationToken);
        var locationIdSet = locations.Select(x => x.Id).ToHashSet();

        foreach (var row in purchaseBillCreateDto.Items)
        {
            if (!itemIdSet.Contains(row.ItemId))
            {
                throw new ArgumentException($"ItemId {row.ItemId} does not exist.");
            }

            if (!locationIdSet.Contains(row.LocationId))
            {
                throw new ArgumentException($"LocationId {row.LocationId} does not exist.");
            }
        }
    }

    private static PurchaseBill BuildPurchaseBill(PurchaseBillCreateDto dto, string? clientRequestId)
    {
        var bill = new PurchaseBill
        {
            ClientRequestId = clientRequestId,
            CreatedAt = dto.CreatedAt ?? DateTime.UtcNow,
            Items = dto.Items.Select(x => new PurchaseBillItem
            {
                ItemId = x.ItemId,
                LocationId = x.LocationId,
                Cost = x.Cost,
                Price = x.Price,
                Quantity = x.Quantity,
                DiscountPercentage = x.DiscountPercentage
            }).ToList()
        };

        bill.TotalAmount = bill.Items.Sum(x => x.Price * x.Quantity * (1 - (x.DiscountPercentage / 100m)));
        return bill;
    }

    private static PurchaseBillViewDto MapToViewDto(PurchaseBill bill)
    {
        return new PurchaseBillViewDto
        {
            Id = bill.Id,
            ClientRequestId = bill.ClientRequestId,
            CreatedAt = bill.CreatedAt,
            TotalAmount = bill.TotalAmount,
            SyncStatus = "Synced",
            Items = bill.Items.Select(x => new PurchaseBillItemViewDto
            {
                Id = x.Id,
                ItemId = x.ItemId,
                ItemName = x.Item?.Name ?? string.Empty,
                LocationId = x.LocationId,
                LocationCode = x.Location?.Code ?? string.Empty,
                LocationName = x.Location?.Name ?? string.Empty,
                Cost = x.Cost,
                Price = x.Price,
                Quantity = x.Quantity,
                DiscountPercentage = x.DiscountPercentage,
                LineTotal = x.Price * x.Quantity * (1 - (x.DiscountPercentage / 100m))
            }).ToList()
        };
    }

    private async Task WriteAuditLogAsync(string action, string? oldValue, string? newValue, CancellationToken cancellationToken)
    {
        await _auditLogRepository.AddAsync(new AuditLog
        {
            Entity = "PurchaseBill",
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
    }
}