using DevMania.Domain.Entities;
using DevMania.Domain.Guilds;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class GuildConfiguration : IEntityTypeConfiguration<Guild>
{
    public void Configure(EntityTypeBuilder<Guild> builder)
    {
        builder.ToTable("Guilds");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.Name).HasMaxLength(Guild.NameMax).IsRequired();
        builder.Property(g => g.Tag).HasMaxLength(4).IsRequired();
        builder.Property(g => g.Description).HasMaxLength(Guild.DescriptionMax);
        builder.Property(g => g.EmblemIcon).HasMaxLength(GuildRules.EmblemMaxLength).IsRequired().HasDefaultValue(GuildRules.DefaultEmblemIcon);
        builder.Property(g => g.EmblemColor).HasMaxLength(GuildRules.EmblemMaxLength).IsRequired().HasDefaultValue(GuildRules.DefaultEmblemColor);
        builder.HasIndex(g => g.Name).IsUnique();
        builder.HasIndex(g => g.Tag).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(g => g.OwnerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GuildMemberConfiguration : IEntityTypeConfiguration<GuildMember>
{
    public void Configure(EntityTypeBuilder<GuildMember> builder)
    {
        builder.ToTable("GuildMembers");
        builder.HasKey(m => new { m.GuildId, m.UserId });

        // Um jogador está em no máximo uma guilda.
        builder.HasIndex(m => m.UserId).IsUnique();
        builder.HasOne<Guild>().WithMany().HasForeignKey(m => m.GuildId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class GuildInviteConfiguration : IEntityTypeConfiguration<GuildInvite>
{
    public void Configure(EntityTypeBuilder<GuildInvite> builder)
    {
        builder.ToTable("GuildInvites");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Ignore(i => i.IsOpen);
        builder.HasIndex(i => new { i.GuildId, i.UserId });
        builder.HasOne<Guild>().WithMany().HasForeignKey(i => i.GuildId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(i => i.InvitedById).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GuildActivityConfiguration : IEntityTypeConfiguration<GuildActivity>
{
    public void Configure(EntityTypeBuilder<GuildActivity> builder)
    {
        builder.ToTable("GuildActivities", t => t.HasCheckConstraint("CK_GuildActivities_Damage", "`Damage` >= 0"));
        builder.HasKey(a => a.Id);
        builder.Property(a => a.SourceKey).HasMaxLength(GuildActivity.SourceKeyMax).IsRequired();

        // A mesma quest ou questão de treino conta uma vez só.
        builder.HasIndex(a => new { a.UserId, a.SourceKey }).IsUnique();
        builder.HasIndex(a => new { a.GuildId, a.CreatedAt });
        builder.HasOne<Guild>().WithMany().HasForeignKey(a => a.GuildId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class GuildRewardConfiguration : IEntityTypeConfiguration<GuildReward>
{
    public void Configure(EntityTypeBuilder<GuildReward> builder)
    {
        builder.ToTable("GuildRewards", t => t.HasCheckConstraint("CK_GuildRewards_Gold", "`Gold` > 0"));
        builder.HasKey(r => new { r.UserId, r.Kind, r.PeriodKey });
        builder.Property(r => r.PeriodKey).HasMaxLength(40);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class WorldEventConfiguration : IEntityTypeConfiguration<WorldEvent>
{
    public void Configure(EntityTypeBuilder<WorldEvent> builder)
    {
        builder.ToTable("WorldEvents", t => t.HasCheckConstraint("CK_WorldEvents_Hp", "`HpPerMember` > 0"));
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).HasMaxLength(80).IsRequired();
        builder.Property(e => e.Enemy).HasMaxLength(40).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(300).IsRequired();
        builder.HasIndex(e => e.StartsAt).IsUnique();
    }
}

public sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Channel).HasMaxLength(ChatMessage.ChannelMax).IsRequired();
        builder.Property(m => m.Text).HasMaxLength(ChatMessage.TextMax).IsRequired();
        builder.HasIndex(m => new { m.Channel, m.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
