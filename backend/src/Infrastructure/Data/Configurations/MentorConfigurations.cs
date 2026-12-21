using DevMania.Domain.Entities;
using DevMania.Domain.Mentor;
using DevMania.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class PlayerTopicStatConfiguration : IEntityTypeConfiguration<PlayerTopicStat>
{
    public void Configure(EntityTypeBuilder<PlayerTopicStat> builder)
    {
        builder.ToTable("PlayerTopicStats", t =>
            t.HasCheckConstraint("CK_PlayerTopicStats_Successes", "`Successes` >= 0 AND `Successes` <= `Attempts`"));
        builder.HasKey(s => new { s.UserId, s.Topic });
        builder.Ignore(s => s.SuccessRate);
        builder.Ignore(s => s.TopError);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MentorRecommendationConfiguration : IEntityTypeConfiguration<MentorRecommendation>
{
    public void Configure(EntityTypeBuilder<MentorRecommendation> builder)
    {
        builder.ToTable("MentorRecommendations");
        builder.HasKey(r => new { r.UserId, r.Date, r.Order });
        builder.Property(r => r.Text).HasMaxLength(MentorRecommendation.TextMaxLength).IsRequired();
        builder.Property(r => r.Link).HasMaxLength(120);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MentorStateConfiguration : IEntityTypeConfiguration<MentorState>
{
    public void Configure(EntityTypeBuilder<MentorState> builder)
    {
        builder.ToTable("MentorStates");
        builder.HasKey(s => s.UserId);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<MentorState>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class FreeTrainingCreditConfiguration : IEntityTypeConfiguration<FreeTrainingCredit>
{
    public void Configure(EntityTypeBuilder<FreeTrainingCredit> builder)
    {
        builder.ToTable("FreeTrainingCredits");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Ignore(c => c.IsUsed);

        // Uma quest dá no máximo um crédito.
        builder.HasIndex(c => new { c.UserId, c.QuestId }).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Quest>().WithMany().HasForeignKey(c => c.QuestId).OnDelete(DeleteBehavior.Restrict);
    }
}
