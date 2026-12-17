using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class PlayerProfileConfiguration : IEntityTypeConfiguration<PlayerProfile>
{
    public void Configure(EntityTypeBuilder<PlayerProfile> builder)
    {
        builder.ToTable("PlayerProfiles", t =>
        {
            t.HasCheckConstraint("CK_PlayerProfiles_GoldBalance", "`GoldBalance` >= 0");
            t.HasCheckConstraint("CK_PlayerProfiles_JewelBalance", "`JewelBalance` >= 0");
        });

        builder.HasKey(p => p.UserId);
        builder.Property(p => p.DisplayName).HasMaxLength(PlayerProfile.DisplayNameMaxLength).IsRequired();
        builder.Property(p => p.Bio).HasMaxLength(PlayerProfile.BioMaxLength);
        builder.Property(p => p.Version).IsConcurrencyToken();

        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<PlayerProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(p => p.Master).WithMany().HasForeignKey(p => p.MasterId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class MasterConfiguration : IEntityTypeConfiguration<Master>
{
    public void Configure(EntityTypeBuilder<Master> builder)
    {
        builder.ToTable("Masters");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Name).HasMaxLength(60).IsRequired();
        builder.Property(m => m.Title).HasMaxLength(60).IsRequired();
        builder.Property(m => m.Description).HasMaxLength(500).IsRequired();
        builder.Property(m => m.ImageUrl).HasMaxLength(300).IsRequired();
        builder.Property(m => m.Traits).HasJsonConversion();

        builder.HasData(MasterSeed.All);
    }
}

public sealed class PlayerModeRatingConfiguration : IEntityTypeConfiguration<PlayerModeRating>
{
    public void Configure(EntityTypeBuilder<PlayerModeRating> builder)
    {
        builder.ToTable("PlayerModeRatings", t => t.HasCheckConstraint("CK_PlayerModeRatings_Rating", "`Rating` >= 0"));
        builder.HasKey(r => new { r.UserId, r.Mode });

        // Matchmaking procura oponentes pelo rating do modo (seção 11.7).
        builder.HasIndex(r => new { r.Mode, r.Rating });

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PlayerLeagueConfiguration : IEntityTypeConfiguration<PlayerLeague>
{
    public void Configure(EntityTypeBuilder<PlayerLeague> builder)
    {
        builder.ToTable("PlayerLeagues", t =>
            t.HasCheckConstraint("CK_PlayerLeagues_Division", "`Division` IS NULL OR (`Division` BETWEEN 1 AND 4)"));
        builder.HasKey(l => l.UserId);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<PlayerLeague>(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries", t =>
        {
            t.HasCheckConstraint("CK_LedgerEntries_Amount", "`Amount` <> 0");
            t.HasCheckConstraint("CK_LedgerEntries_BalanceAfter", "`BalanceAfter` >= 0");
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.RefType).HasMaxLength(40);
        builder.Property(e => e.RefId).HasMaxLength(64);
        builder.HasIndex(e => new { e.UserId, e.CreatedAt });

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GameModeSettingConfiguration : IEntityTypeConfiguration<GameModeSetting>
{
    public void Configure(EntityTypeBuilder<GameModeSetting> builder)
    {
        builder.ToTable("GameModes");
        builder.HasKey(m => m.Mode);
        builder.Property(m => m.Mode).ValueGeneratedNever();
        builder.Property(m => m.BitsMultiplier).HasPrecision(4, 2);

        builder.HasData(GameModeSeed.All);
    }
}

public sealed class EmailVerificationCodeConfiguration : IEntityTypeConfiguration<EmailVerificationCode>
{
    public void Configure(EntityTypeBuilder<EmailVerificationCode> builder)
    {
        builder.ToTable("EmailVerificationCodes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Email).HasMaxLength(254).IsRequired();
        builder.Property(c => c.CodeHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(c => new { c.Email, c.CreatedAt });
    }
}
