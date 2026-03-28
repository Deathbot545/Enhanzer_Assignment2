using Backend.Api.DTOs;

namespace Backend.Api.Services;

public interface IItemService
{
    Task<IReadOnlyList<ItemDto>> GetAllItemsAsync(CancellationToken cancellationToken = default);
}