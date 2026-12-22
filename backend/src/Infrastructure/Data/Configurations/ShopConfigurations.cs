using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("Items", t =>
        {
            // Brinde sem preço, ou exatamente um preço positivo.
            t.HasCheckConstraint("CK_Items_Price",
                "(`IsStarter` AND `PriceGold` IS NULL AND `PriceJewel` IS NULL) OR " +
                "(NOT `IsStarter` AND (`PriceGold` IS NULL) <> (`PriceJewel` IS NULL) AND COALESCE(`PriceGold`, `PriceJewel`) > 0)");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Name).HasMaxLength(Item.NameMaxLength).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(Item.DescriptionMaxLength).IsRequired();
        builder.Property(i => i.AssetUrl).HasMaxLength(300);
        builder.Ignore(i => i.Currency);
        builder.Ignore(i => i.Price);

        builder.HasIndex(i => new { i.IsActive, i.Type, i.Slot });

        builder.HasData(ShopSeed.All);
    }
}

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("Inventory");

        // A chave impede o mesmo item duas vezes, mesmo com duas compras simultâneas.
        builder.HasKey(i => new { i.UserId, i.ItemId });

        builder.HasOne<Item>().WithMany().HasForeignKey(i => i.ItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PetStateConfiguration : IEntityTypeConfiguration<PetState>
{
    public void Configure(EntityTypeBuilder<PetState> builder)
    {
        builder.ToTable("PetStates", t =>
        {
            t.HasCheckConstraint("CK_PetStates_Hunger", "`Hunger` BETWEEN 0 AND 100");
            t.HasCheckConstraint("CK_PetStates_Happiness", "`Happiness` BETWEEN 0 AND 100");
        });

        builder.HasKey(p => new { p.UserId, p.ItemId });
        builder.Property(p => p.Nickname).HasMaxLength(PetState.NicknameMaxLength);

        // Só tem estado o pet que está no inventário.
        builder.HasOne<InventoryItem>().WithOne().HasForeignKey<PetState>(p => new { p.UserId, p.ItemId }).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EquippedItemConfiguration : IEntityTypeConfiguration<EquippedItem>
{
    public void Configure(EntityTypeBuilder<EquippedItem> builder)
    {
        builder.ToTable("EquippedItems");

        // Um item por slot.
        builder.HasKey(e => new { e.UserId, e.Slot });

        // Só se equipa o que está no inventário.
        builder.HasOne<InventoryItem>().WithMany().HasForeignKey(e => new { e.UserId, e.ItemId }).OnDelete(DeleteBehavior.Cascade);
    }
}
