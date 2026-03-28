using Backend.Api.DTOs;
using Backend.Api.Repositories;

namespace Backend.Api.Services;

public class ItemService : IItemService
{
    private readonly IItemRepository _itemRepository;

    public ItemService(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public async Task<IReadOnlyList<ItemDto>> GetAllItemsAsync(CancellationToken cancellationToken = default)
    {
        var items = await _itemRepository.GetAllAsync(cancellationToken);
        return items.Select(x => new ItemDto(x.Id, x.Name)).ToList();
    }
}