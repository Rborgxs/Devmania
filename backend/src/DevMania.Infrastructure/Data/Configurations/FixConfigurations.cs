using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class FixProjectConfiguration : IEntityTypeConfiguration<FixProject>
{
    public void Configure(EntityTypeBuilder<FixProject> builder)
    {
        builder.ToTable("FixProjects");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Title).HasMaxLength(FixProject.TitleMaxLength).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text").IsRequired();

        // Sorteio por dificuldade.
        builder.HasIndex(p => new { p.Difficulty, p.League });

        builder.HasMany(p => p.Files).WithOne().HasForeignKey(f => f.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Tests).WithOne().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);

        builder.HasData(FixSeed.Projects);
    }
}

public sealed class FixProjectFileConfiguration : IEntityTypeConfiguration<FixProjectFile>
{
    public void Configure(EntityTypeBuilder<FixProjectFile> builder)
    {
        builder.ToTable("FixProjectFiles");
        builder.HasKey(f => new { f.ProjectId, f.Path });
        builder.Property(f => f.Path).HasMaxLength(FixProjectFile.PathMaxLength);
        builder.Property(f => f.Content).HasColumnType("text").IsRequired();

        builder.HasData(FixSeed.Files);
    }
}

public sealed class FixProjectTestConfiguration : IEntityTypeConfiguration<FixProjectTest>
{
    public void Configure(EntityTypeBuilder<FixProjectTest> builder)
    {
        builder.ToTable("FixProjectTests");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Module).HasMaxLength(FixProjectFile.PathMaxLength).IsRequired();
        builder.Property(t => t.FunctionName).HasMaxLength(80).IsRequired();
        builder.Property(t => t.InputJson).HasColumnType("text").IsRequired();
        builder.Property(t => t.ExpectedJson).HasColumnType("text").IsRequired();
        builder.HasIndex(t => new { t.ProjectId, t.Order }).IsUnique();

        builder.HasData(FixSeed.Tests);
    }
}

public sealed class FixVariantConfiguration : IEntityTypeConfiguration<FixVariant>
{
    public void Configure(EntityTypeBuilder<FixVariant> builder)
    {
        builder.ToTable("FixVariants");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedOnAdd();
        builder.Property(v => v.BugsJson).HasColumnType("text").IsRequired();

        // Estoque do job e sorteio na partida.
        builder.HasIndex(v => v.ProjectId);

        builder.HasOne<FixProject>().WithMany().HasForeignKey(v => v.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
