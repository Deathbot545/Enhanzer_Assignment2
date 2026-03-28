using Backend.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Item> Items => Set<Item>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<PurchaseBill> PurchaseBills => Set<PurchaseBill>();
    public DbSet<PurchaseBillItem> PurchaseBillItems => Set<PurchaseBillItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Item>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(100);
            entity.HasData(
                new Item { Id = 1, Name = "Mango" },
                new Item { Id = 2, Name = "Apple" },
                new Item { Id = 3, Name = "Banana" },
                new Item { Id = 4, Name = "Orange" },
                new Item { Id = 5, Name = "Grapes" },
                new Item { Id = 6, Name = "Kiwi" },
                new Item { Id = 7, Name = "Strawberry" });
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).IsRequired().HasMaxLength(20);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(150);
            entity.HasData(
                new Location { Id = 1, Code = "LOC001", Name = "Warehouse A" },
                new Location { Id = 2, Code = "LOC002", Name = "Warehouse B" },
                new Location { Id = 3, Code = "LOC003", Name = "Main Store" });
        });

        modelBuilder.Entity<PurchaseBill>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ClientRequestId).HasMaxLength(64);
            entity.Property(x => x.CreatedAt).IsRequired();
            entity.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            entity.HasIndex(x => x.ClientRequestId)
                .IsUnique()
                .HasFilter("[ClientRequestId] IS NOT NULL");

            entity.HasMany(x => x.Items)
                .WithOne(x => x.PurchaseBill)
                .HasForeignKey(x => x.PurchaseBillId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PurchaseBillItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Cost).HasColumnType("decimal(18,2)");
            entity.Property(x => x.Price).HasColumnType("decimal(18,2)");
            entity.Property(x => x.Quantity).HasColumnType("decimal(18,2)");
            entity.Property(x => x.DiscountPercentage).HasColumnType("decimal(5,2)");

            entity.HasOne(x => x.Item)
                .WithMany(x => x.PurchaseBillItems)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Location)
                .WithMany(x => x.PurchaseBillItems)
                .HasForeignKey(x => x.LocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("Audit_Logs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Entity).IsRequired().HasMaxLength(100);
            entity.Property(x => x.Action).IsRequired().HasMaxLength(50);
            entity.Property(x => x.OldValue).HasColumnType("nvarchar(max)");
            entity.Property(x => x.NewValue).HasColumnType("nvarchar(max)");
            entity.Property(x => x.CreatedAt).IsRequired();
        });
    }
}