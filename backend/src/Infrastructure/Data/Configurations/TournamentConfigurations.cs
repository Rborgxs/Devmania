using DevMania.Domain.Tournaments;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class TournamentConfiguration : IEntityTypeConfiguration<Tournament>
{
    public void Configure(EntityTypeBuilder<Tournament> builder)
    {
        builder.ToTable("Tournaments", t => t.HasCheckConstraint("CK_Tournaments_EntryCount", "`EntryCount` BETWEEN 0 AND 8"));
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.SeasonKey).HasMaxLength(Tournament.SeasonKeyMax).IsRequired();
        builder.Property(t => t.Version).IsConcurrencyToken();

        // Um torneio por semana.
        builder.HasIndex(t => t.FridayDate).IsUnique();
        builder.HasIndex(t => t.Status);
    }
}

public sealed class TournamentEntryConfiguration : IEntityTypeConfiguration<TournamentEntry>
{
    public void Configure(EntityTypeBuilder<TournamentEntry> builder)
    {
        builder.ToTable("TournamentEntries");
        builder.HasKey(e => new { e.TournamentId, e.UserId });
        builder.HasOne<Tournament>().WithMany().HasForeignKey(e => e.TournamentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TournamentMatchConfiguration : IEntityTypeConfiguration<TournamentMatch>
{
    public void Configure(EntityTypeBuilder<TournamentMatch> builder)
    {
        builder.ToTable("TournamentMatches", t => t.HasCheckConstraint("CK_TournamentMatches_Round", "`Round` BETWEEN 1 AND 3"));
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Version).IsConcurrencyToken();
        builder.Ignore(m => m.IsResolved);
        builder.Ignore(m => m.HasBothPlayers);
        builder.Ignore(m => m.BothReady);
        builder.Ignore(m => m.Players);
        builder.HasIndex(m => new { m.TournamentId, m.Round, m.Slot }).IsUnique();
        builder.HasIndex(m => m.MatchId);
        builder.HasOne<Tournament>().WithMany().HasForeignKey(m => m.TournamentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.PlayerAId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.PlayerBId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(m => m.WinnerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TournamentPrizeConfiguration : IEntityTypeConfiguration<TournamentPrize>
{
    public void Configure(EntityTypeBuilder<TournamentPrize> builder)
    {
        builder.ToTable("TournamentPrizes", t => t.HasCheckConstraint("CK_TournamentPrizes_Amount", "`Amount` > 0"));

        // Um prêmio por jogador e torneio: impede pagar duas vezes.
        builder.HasKey(p => new { p.TournamentId, p.UserId });
        builder.HasOne<Tournament>().WithMany().HasForeignKey(p => p.TournamentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
