using DevMania.Domain.Entities;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class PlayerStreakConfiguration : IEntityTypeConfiguration<PlayerStreak>
{
    public void Configure(EntityTypeBuilder<PlayerStreak> builder)
    {
        builder.ToTable("PlayerStreaks");
        builder.HasKey(s => s.UserId);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<PlayerStreak>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PlayerSettingsConfiguration : IEntityTypeConfiguration<PlayerSettings>
{
    public void Configure(EntityTypeBuilder<PlayerSettings> builder)
    {
        builder.ToTable("PlayerSettings");
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.MentorTips).HasDefaultValue(true);
        builder.Property(s => s.Invites).HasDefaultValue(true);
        builder.Property(s => s.Events).HasDefaultValue(true);
        builder.Property(s => s.PetCare).HasDefaultValue(true);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<PlayerSettings>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("InboxMessages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Title).HasMaxLength(InboxMessage.TitleMaxLength).IsRequired();
        builder.Property(m => m.Body).HasMaxLength(InboxMessage.BodyMaxLength).IsRequired();
        builder.HasIndex(m => new { m.UserId, m.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        builder.ToTable("Friendships");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();

        // Um vínculo por par, em qualquer sentido.
        builder.HasIndex(f => new { f.UserLow, f.UserHigh }).IsUnique();
        builder.HasIndex(f => f.AddresseeId);

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(f => f.RequesterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(f => f.AddresseeId).OnDelete(DeleteBehavior.Cascade);
    }
}
