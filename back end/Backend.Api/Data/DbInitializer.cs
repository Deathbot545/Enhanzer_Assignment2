using Backend.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context)
    {
        var locationSeeds = new List<Location>
        {
            new() { Code = "LOC001", Name = "Warehouse A" },
            new() { Code = "LOC002", Name = "Warehouse B" },
            new() { Code = "LOC003", Name = "Main Store" }
        };

        foreach (var location in locationSeeds)
        {
            var exists = await context.Locations.AnyAsync(x => x.Code == location.Code);
            if (!exists)
            {
                await context.Locations.AddAsync(location);
            }
        }

        var itemNames = new[]
        {
            "Mango", "Apple", "Banana", "Orange", "Grapes", "Kiwi", "Strawberry"
        };

        foreach (var itemName in itemNames)
        {
            var exists = await context.Items.AnyAsync(x => x.Name == itemName);
            if (!exists)
            {
                await context.Items.AddAsync(new Item { Name = itemName });
            }
        }

        await context.SaveChangesAsync();
    }
}
