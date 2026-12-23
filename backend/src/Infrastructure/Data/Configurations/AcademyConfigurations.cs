using DevMania.Domain.Academy;
using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class TrainingProblemConfiguration : IEntityTypeConfiguration<TrainingProblem>
{
    public void Configure(EntityTypeBuilder<TrainingProblem> builder)
    {
        builder.ToTable("TrainingProblems");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Title).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text").IsRequired();
        builder.Property(p => p.FunctionName).HasMaxLength(80).IsRequired();
        builder.Property(p => p.StarterCode).HasColumnType("text").IsRequired();
        builder.Property(p => p.Examples).HasColumnName("ExamplesJson").HasJsonConversion();
        builder.Property(p => p.Hints).HasColumnName("HintsJson").HasJsonConversion();
        builder.HasIndex(p => new { p.Topic, p.Difficulty });
        builder.HasMany(p => p.Tests).WithOne().HasForeignKey(t => t.TrainingProblemId).OnDelete(DeleteBehavior.Cascade);

        builder.HasData(TrainingSeed.Problems);
    }
}

public sealed class TrainingProblemTestConfiguration : IEntityTypeConfiguration<TrainingProblemTest>
{
    public void Configure(EntityTypeBuilder<TrainingProblemTest> builder)
    {
        builder.ToTable("TrainingProblemTests");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.InputJson).HasColumnType("text").IsRequired();
        builder.Property(t => t.ExpectedJson).HasColumnType("text").IsRequired();
        builder.HasIndex(t => new { t.TrainingProblemId, t.Order }).IsUnique();

        builder.HasData(TrainingSeed.Tests);
    }
}

public sealed class TrainingSessionConfiguration : IEntityTypeConfiguration<TrainingSession>
{
    public void Configure(EntityTypeBuilder<TrainingSession> builder)
    {
        builder.ToTable("TrainingSessions", t =>
        {
            t.HasCheckConstraint("CK_TrainingSessions_Count", "`QuestionCount` IN (1, 3, 5)");
            t.HasCheckConstraint("CK_TrainingSessions_Paid", "`PaidGold` >= 0");
        });
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Ignore(s => s.IsFinished);
        builder.Ignore(s => s.IsAbandoned);
        builder.HasIndex(s => new { s.UserId, s.StartedAt });
        builder.HasMany(s => s.Items).WithOne().HasForeignKey(i => i.SessionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TrainingSessionItemConfiguration : IEntityTypeConfiguration<TrainingSessionItem>
{
    public void Configure(EntityTypeBuilder<TrainingSessionItem> builder)
    {
        builder.ToTable("TrainingSessionItems");
        builder.HasKey(i => new { i.SessionId, i.Order });
        builder.HasIndex(i => i.TrainingProblemId);
        builder.HasOne<TrainingProblem>().WithMany().HasForeignKey(i => i.TrainingProblemId).OnDelete(DeleteBehavior.Restrict);
    }
}
