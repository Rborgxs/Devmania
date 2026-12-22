using DevMania.Domain.Entities;
using DevMania.Domain.Solutions;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class QuestSolutionConfiguration : IEntityTypeConfiguration<QuestSolution>
{
    public void Configure(EntityTypeBuilder<QuestSolution> builder)
    {
        builder.ToTable("QuestSolutions", t => t.HasCheckConstraint("CK_QuestSolutions_Attempts", "`Attempts` >= 1"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Code).HasColumnType("mediumtext").IsRequired();
        builder.Property(s => s.NormalizedHash).HasMaxLength(QuestSolution.HashLength).IsFixedLength().IsRequired();

        // Uma solução por jogador, problema e linguagem; o "semelhante" agrupa pelo hash.
        builder.HasIndex(s => new { s.UserId, s.QuestProblemId, s.Language }).IsUnique();
        builder.HasIndex(s => new { s.QuestProblemId, s.Language, s.NormalizedHash });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<QuestProblem>().WithMany().HasForeignKey(s => s.QuestProblemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SolutionLikeConfiguration : IEntityTypeConfiguration<SolutionLike>
{
    public void Configure(EntityTypeBuilder<SolutionLike> builder)
    {
        builder.ToTable("SolutionLikes");
        builder.HasKey(l => new { l.SolutionId, l.UserId });
        builder.HasOne<QuestSolution>().WithMany().HasForeignKey(l => l.SolutionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SolutionCommentConfiguration : IEntityTypeConfiguration<SolutionComment>
{
    public void Configure(EntityTypeBuilder<SolutionComment> builder)
    {
        builder.ToTable("SolutionComments");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Text).HasMaxLength(SolutionComment.TextMax).IsRequired();
        builder.HasIndex(c => new { c.SolutionId, c.Id });
        builder.HasOne<QuestSolution>().WithMany().HasForeignKey(c => c.SolutionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
