using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class QuestProblemConfiguration : IEntityTypeConfiguration<QuestProblem>
{
    public void Configure(EntityTypeBuilder<QuestProblem> builder)
    {
        builder.ToTable("QuestProblems", t =>
        {
            t.HasCheckConstraint("CK_QuestProblems_WeeklyLevel", "`WeeklyLevel` IS NULL OR (`WeeklyLevel` BETWEEN 1 AND 7)");
            t.HasCheckConstraint("CK_QuestProblems_KindShape",
                "(`Kind` = 1 AND `Difficulty` IS NOT NULL AND `WeeklyLevel` IS NULL) OR (`Kind` = 2 AND `Difficulty` IS NULL AND `WeeklyLevel` IS NOT NULL)");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Title).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text").IsRequired();
        builder.Property(p => p.Rules).HasColumnName("RulesJson").HasJsonConversion();
        builder.Property(p => p.Restrictions).HasColumnName("RestrictionsJson").HasJsonConversion();
        builder.Property(p => p.Examples).HasColumnName("ExamplesJson").HasJsonConversion();

        // A rotação das quests do dia procura problemas aprovados por tipo e dificuldade ou nível.
        builder.HasIndex(p => new { p.Kind, p.ReviewStatus, p.Difficulty, p.WeeklyLevel });

        builder.HasMany(p => p.Tests).WithOne().HasForeignKey(t => t.QuestProblemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Starters).WithOne().HasForeignKey(s => s.QuestProblemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Hints).WithOne().HasForeignKey(h => h.QuestProblemId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Files).WithOne().HasForeignKey(f => f.QuestProblemId).OnDelete(DeleteBehavior.Cascade);
        builder.Ignore(p => p.IsProject);

        builder.HasData(PracticeSeed.Problems);
    }
}

public sealed class QuestProblemTestConfiguration : IEntityTypeConfiguration<QuestProblemTest>
{
    public void Configure(EntityTypeBuilder<QuestProblemTest> builder)
    {
        builder.ToTable("QuestProblemTests");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.InputJson).HasColumnType("text").IsRequired();
        builder.Property(t => t.ExpectedJson).HasColumnType("text").IsRequired();
        builder.HasIndex(t => new { t.QuestProblemId, t.Order }).IsUnique();
        builder.Property(t => t.Module).HasMaxLength(QuestProblemFile.PathMax);

        builder.HasData(PracticeSeed.Tests);
    }
}

public sealed class QuestProblemStarterConfiguration : IEntityTypeConfiguration<QuestProblemStarter>
{
    public void Configure(EntityTypeBuilder<QuestProblemStarter> builder)
    {
        builder.ToTable("QuestProblemStarters");
        builder.HasKey(s => new { s.QuestProblemId, s.Language });
        builder.Property(s => s.FunctionName).HasMaxLength(80).IsRequired();
        builder.Property(s => s.StarterCode).HasColumnType("text").IsRequired();

        builder.HasData(PracticeSeed.Starters);
    }
}

public sealed class QuestProblemHintConfiguration : IEntityTypeConfiguration<QuestProblemHint>
{
    public void Configure(EntityTypeBuilder<QuestProblemHint> builder)
    {
        builder.ToTable("QuestProblemHints", t => t.HasCheckConstraint("CK_QuestProblemHints_Order", "`Order` BETWEEN 1 AND 3"));
        builder.HasKey(h => new { h.QuestProblemId, h.Order });
        builder.Property(h => h.Text).HasMaxLength(1000).IsRequired();

        builder.HasData(PracticeSeed.Hints);
    }
}

public sealed class QuestConfiguration : IEntityTypeConfiguration<Quest>
{
    public void Configure(EntityTypeBuilder<Quest> builder)
    {
        builder.ToTable("Quests", t =>
        {
            t.HasCheckConstraint("CK_Quests_DayLevel", "`DayLevel` IS NULL OR (`DayLevel` BETWEEN 1 AND 7)");
            t.HasCheckConstraint("CK_Quests_Slot", "`Slot` BETWEEN 0 AND 3");
        });

        builder.HasKey(q => q.Id);

        // Uma quest por vaga e dia: 0 = semanal, 1 a 3 = diárias. Evita duplicar na criação sob demanda.
        builder.HasIndex(q => new { q.Date, q.Slot }).IsUnique();

        builder.HasOne(q => q.Problem).WithMany().HasForeignKey(q => q.QuestProblemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class QuestSessionConfiguration : IEntityTypeConfiguration<QuestSession>
{
    public void Configure(EntityTypeBuilder<QuestSession> builder)
    {
        builder.ToTable("QuestSessions", t => t.HasCheckConstraint("CK_QuestSessions_Accumulated", "`AccumulatedMs` >= 0"));
        builder.HasKey(s => new { s.UserId, s.QuestId });
        builder.Ignore(s => s.Running);
        builder.HasIndex(s => new { s.UserId, s.ActiveSince });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Quest>().WithMany().HasForeignKey(s => s.QuestId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuestHintUnlockConfiguration : IEntityTypeConfiguration<QuestHintUnlock>
{
    public void Configure(EntityTypeBuilder<QuestHintUnlock> builder)
    {
        builder.ToTable("QuestHintUnlocks", t => t.HasCheckConstraint("CK_QuestHintUnlocks_HintOrder", "`HintOrder` BETWEEN 1 AND 3"));
        builder.HasKey(u => new { u.UserId, u.QuestId, u.HintOrder });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(u => u.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Quest>().WithMany().HasForeignKey(u => u.QuestId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuestCompletionConfiguration : IEntityTypeConfiguration<QuestCompletion>
{
    public void Configure(EntityTypeBuilder<QuestCompletion> builder)
    {
        builder.ToTable("QuestCompletions", t => t.HasCheckConstraint("CK_QuestCompletions_HintsUsed", "`HintsUsed` BETWEEN 0 AND 3"));

        // A chave composta garante uma conclusão (e uma recompensa) por jogador e quest.
        builder.HasKey(c => new { c.UserId, c.QuestId });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Quest>().WithMany().HasForeignKey(c => c.QuestId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submissions", t =>
            t.HasCheckConstraint("CK_Submissions_Tests", "`PassedTests` >= 0 AND `PassedTests` <= `TotalTests`"));

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Code).HasColumnType("mediumtext").IsRequired();
        builder.HasIndex(s => new { s.UserId, s.CreatedAt });
        builder.HasIndex(s => s.QuestId);
        builder.HasIndex(s => s.MatchId);
        builder.HasIndex(s => new { s.Kind, s.CreatedAt });

        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Quest>().WithMany().HasForeignKey(s => s.QuestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Match>().WithMany().HasForeignKey(s => s.MatchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<DevMania.Domain.Academy.TrainingProblem>().WithMany().HasForeignKey(s => s.TrainingProblemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TerminalCommandConfiguration : IEntityTypeConfiguration<TerminalCommand>
{
    public void Configure(EntityTypeBuilder<TerminalCommand> builder)
    {
        builder.ToTable("TerminalCommands");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Command).HasMaxLength(TerminalCommand.MaxCommandLength).IsRequired();
        builder.Property(c => c.Response).HasColumnType("text").IsRequired();
        builder.HasIndex(c => c.Command).IsUnique();

        builder.HasData(TerminalCommandSeed.All);
    }
}

public sealed class QuestProblemFileConfiguration : IEntityTypeConfiguration<QuestProblemFile>
{
    public void Configure(EntityTypeBuilder<QuestProblemFile> builder)
    {
        builder.ToTable("QuestProblemFiles");
        builder.HasKey(f => new { f.QuestProblemId, f.Path });
        builder.Property(f => f.Path).HasMaxLength(QuestProblemFile.PathMax);
        builder.Property(f => f.Content).HasColumnType("text").IsRequired();

        builder.HasData(PracticeSeed.Files);
    }
}

public sealed class QuestProblemLikeConfiguration : IEntityTypeConfiguration<QuestProblemLike>
{
    public void Configure(EntityTypeBuilder<QuestProblemLike> builder)
    {
        builder.ToTable("QuestProblemLikes");
        builder.HasKey(l => new { l.UserId, l.QuestProblemId });
        builder.HasIndex(l => l.QuestProblemId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<QuestProblem>().WithMany().HasForeignKey(l => l.QuestProblemId).OnDelete(DeleteBehavior.Cascade);
    }
}
