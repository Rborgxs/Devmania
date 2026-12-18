using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class LeagueWeekConfiguration : IEntityTypeConfiguration<LeagueWeek>
{
    public void Configure(EntityTypeBuilder<LeagueWeek> builder)
    {
        builder.ToTable("LeagueWeeks", t => t.HasCheckConstraint("CK_LeagueWeeks_Period", "`EndsAt` >= `StartsAt`"));
        builder.HasKey(w => w.Id);

        // Uma semana por início: duas partidas terminando juntas não criam a semana duas vezes.
        builder.HasIndex(w => w.StartsAt).IsUnique();

        // O job procura as semanas abertas que já terminaram.
        builder.HasIndex(w => new { w.Status, w.EndsAt });
    }
}

public sealed class LeagueGroupConfiguration : IEntityTypeConfiguration<LeagueGroup>
{
    public void Configure(EntityTypeBuilder<LeagueGroup> builder)
    {
        builder.ToTable("LeagueGroups", t =>
        {
            t.HasCheckConstraint("CK_LeagueGroups_Division", "`Division` BETWEEN 1 AND 4");
            t.HasCheckConstraint("CK_LeagueGroups_MemberCount",
                $"`MemberCount` >= 0 AND (`League` = {(int)League.Cristal} OR `MemberCount` <= {LeagueRules.GroupSize})");
        });

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Version).IsConcurrencyToken();

        // Procura de grupo aberto da divisão na semana.
        builder.HasIndex(g => new { g.WeekId, g.League, g.Division });

        builder.HasOne<LeagueWeek>().WithMany().HasForeignKey(g => g.WeekId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LeagueGroupMemberConfiguration : IEntityTypeConfiguration<LeagueGroupMember>
{
    public void Configure(EntityTypeBuilder<LeagueGroupMember> builder)
    {
        builder.ToTable("LeagueGroupMembers", t =>
        {
            t.HasCheckConstraint("CK_LeagueGroupMembers_Division", "`Division` BETWEEN 1 AND 4");
            t.HasCheckConstraint("CK_LeagueGroupMembers_Bits", "`Bits` >= 0");
            t.HasCheckConstraint("CK_LeagueGroupMembers_Matches",
                $"`MatchesCounted` BETWEEN 0 AND {BitsCalculator.MatchesCountedPerWeek} AND `MatchesPlayed` >= `MatchesCounted`");
            t.HasCheckConstraint("CK_LeagueGroupMembers_FinalPosition", "`FinalPosition` IS NULL OR `FinalPosition` >= 1");
        });

        builder.HasKey(m => m.Id);

        // Bits com uma casa: o Style gera meio bit (137,5).
        builder.Property(m => m.Bits).HasPrecision(7, 1);

        // Uma linha por jogador e semana.
        builder.HasIndex(m => new { m.WeekId, m.UserId }).IsUnique();
        builder.HasIndex(m => m.UserId);

        builder.HasOne<LeagueWeek>().WithMany().HasForeignKey(m => m.WeekId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Group).WithMany().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
