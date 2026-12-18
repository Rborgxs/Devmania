using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class DuelProblemConfiguration : IEntityTypeConfiguration<DuelProblem>
{
    public void Configure(EntityTypeBuilder<DuelProblem> builder)
    {
        builder.ToTable("DuelProblems");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Title).HasMaxLength(DuelProblem.TitleMaxLength).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text").IsRequired();
        builder.Property(p => p.FunctionName).HasMaxLength(80).IsRequired();
        builder.Property(p => p.StarterCode).HasColumnType("text").IsRequired();
        builder.Property(p => p.Examples).HasColumnName("ExamplesJson").HasJsonConversion();

        // O sorteio procura problemas aprovados, fora da colocação, por dificuldade e liga.
        builder.HasIndex(p => new { p.ReviewStatus, p.IsPlacement, p.Difficulty, p.League });

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.AuthorId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(p => p.Tests).WithOne().HasForeignKey(t => t.DuelProblemId).OnDelete(DeleteBehavior.Cascade);

        builder.HasData(DuelSeed.Problems);
    }
}

public sealed class DuelProblemTestConfiguration : IEntityTypeConfiguration<DuelProblemTest>
{
    public void Configure(EntityTypeBuilder<DuelProblemTest> builder)
    {
        builder.ToTable("DuelProblemTests");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.InputJson).HasColumnType("text").IsRequired();
        builder.Property(t => t.ExpectedJson).HasColumnType("text").IsRequired();
        builder.HasIndex(t => new { t.DuelProblemId, t.Order }).IsUnique();

        builder.HasData(DuelSeed.Tests);
    }
}

public sealed class PlacementChallengeConfiguration : IEntityTypeConfiguration<PlacementChallenge>
{
    public void Configure(EntityTypeBuilder<PlacementChallenge> builder)
    {
        builder.ToTable("PlacementChallenges", t =>
        {
            t.HasCheckConstraint("CK_PlacementChallenges_Order", "`Order` BETWEEN 1 AND 3");
            t.HasCheckConstraint("CK_PlacementChallenges_Points", "`Points` IN (25, 50, 100)");
        });

        builder.HasKey(c => c.Order);
        builder.Property(c => c.Order).ValueGeneratedNever();
        builder.HasOne<DuelProblem>().WithMany().HasForeignKey(c => c.DuelProblemId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(DuelSeed.PlacementChallenges);
    }
}

public sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("Matches", t => t.HasCheckConstraint("CK_Matches_CurrentRound", "`CurrentRound` BETWEEN 1 AND 3"));
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.BackgroundId).HasMaxLength(60).IsRequired();

        // A restauração depois de um reinício procura as partidas em andamento.
        builder.HasIndex(m => m.Status);

        // WinnerId sem FK: na colocação o vencedor pode ser o PlacementBot, que não é usuário.
        builder.HasMany(m => m.Players).WithOne().HasForeignKey(p => p.MatchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(m => m.Rounds).WithOne().HasForeignKey(r => r.MatchId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MatchPlayerConfiguration : IEntityTypeConfiguration<MatchPlayer>
{
    public void Configure(EntityTypeBuilder<MatchPlayer> builder)
    {
        builder.ToTable("MatchPlayers", t =>
        {
            t.HasCheckConstraint("CK_MatchPlayers_Seat", "`Seat` BETWEEN 1 AND 2");
            t.HasCheckConstraint("CK_MatchPlayers_RoundsWon", "`RoundsWon` BETWEEN 0 AND 2");
            t.HasCheckConstraint("CK_MatchPlayers_SkipsUsed", "`SkipsUsed` BETWEEN 0 AND 2");
            t.HasCheckConstraint("CK_MatchPlayers_Rewards", "`GoldEarned` >= 0 AND `BitsEarned` >= 0");
        });

        builder.HasKey(p => new { p.MatchId, p.UserId });

        // Bits com uma casa: o Style gera meio bit (137,5).
        builder.Property(p => p.BitsEarned).HasPrecision(7, 1);

        // Histórico do jogador.
        builder.HasIndex(p => p.UserId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MatchRoundConfiguration : IEntityTypeConfiguration<MatchRound>
{
    public void Configure(EntityTypeBuilder<MatchRound> builder)
    {
        builder.ToTable("MatchRounds", t =>
        {
            t.HasCheckConstraint("CK_MatchRounds_Number", "`Number` BETWEEN 1 AND 3");
            t.HasCheckConstraint("CK_MatchRounds_ProblemChanges", "`ProblemChanges` >= 0");

            // Exatamente um desafio: problema (Fit), variante de projeto (Fix) ou tela (Style).
            t.HasCheckConstraint("CK_MatchRounds_Challenge",
                "(`DuelProblemId` IS NOT NULL) + (`FixVariantId` IS NOT NULL) + (`StyleTemplateId` IS NOT NULL) = 1");
        });

        builder.HasKey(r => new { r.MatchId, r.Number });
        builder.HasOne<DuelProblem>().WithMany().HasForeignKey(r => r.DuelProblemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FixVariant>().WithMany().HasForeignKey(r => r.FixVariantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StyleTemplate>().WithMany().HasForeignKey(r => r.StyleTemplateId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RecentChallengeConfiguration : IEntityTypeConfiguration<RecentChallenge>
{
    public void Configure(EntityTypeBuilder<RecentChallenge> builder)
    {
        // Exatamente um desafio: problema (Fit), projeto (Fix) ou tela (Style). O modo vem da coluna preenchida.
        builder.ToTable("RecentChallenges", t =>
            t.HasCheckConstraint("CK_RecentChallenges_Challenge",
                "(`DuelProblemId` IS NOT NULL) + (`FixProjectId` IS NOT NULL) + (`StyleTemplateId` IS NOT NULL) = 1"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();
        builder.HasIndex(r => new { r.UserId, r.SeenAt });
        builder.Ignore(r => r.Mode);
        builder.Ignore(r => r.ChallengeId);

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<DuelProblem>().WithMany().HasForeignKey(r => r.DuelProblemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<FixProject>().WithMany().HasForeignKey(r => r.FixProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<StyleTemplate>().WithMany().HasForeignKey(r => r.StyleTemplateId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PlayerReportConfiguration : IEntityTypeConfiguration<PlayerReport>
{
    public void Configure(EntityTypeBuilder<PlayerReport> builder)
    {
        builder.ToTable("PlayerReports", t => t.HasCheckConstraint("CK_PlayerReports_NotSelf", "`ReporterId` <> `ReportedId`"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Comment).HasMaxLength(PlayerReport.CommentMaxLength);
        builder.Property(r => r.ChatLogJson).HasColumnType("text").IsRequired();

        // Fila de moderação (abertas primeiro) e denúncias contra um jogador.
        builder.HasIndex(r => new { r.Status, r.CreatedAt });
        builder.HasIndex(r => r.ReportedId);

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.ReportedId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Match>().WithMany().HasForeignKey(r => r.MatchId).OnDelete(DeleteBehavior.SetNull);
    }
}
