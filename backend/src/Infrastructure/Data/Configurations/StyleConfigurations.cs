using DevMania.Domain.Entities;
using DevMania.Infrastructure.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevMania.Infrastructure.Data.Configurations;

public sealed class StyleTemplateConfiguration : IEntityTypeConfiguration<StyleTemplate>
{
    public void Configure(EntityTypeBuilder<StyleTemplate> builder)
    {
        builder.ToTable("StyleTemplates", t =>
        {
            t.HasCheckConstraint("CK_StyleTemplates_Viewport", "`ViewportWidth` BETWEEN 200 AND 1280 AND `ViewportHeight` BETWEEN 150 AND 960");
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Title).HasMaxLength(StyleTemplate.TitleMaxLength).IsRequired();
        builder.Property(t => t.Description).HasColumnType("text").IsRequired();
        builder.Property(t => t.ReferenceHtml).HasColumnType("mediumtext").IsRequired();

        // PNG da referência (dezenas de KB): renderizado pelo StyleReferenceJob.
        builder.Property(t => t.ReferenceImage).HasColumnType("mediumblob");
        builder.Ignore(t => t.IsRendered);

        // Sorteio por dificuldade.
        builder.HasIndex(t => new { t.Difficulty, t.League });

        builder.HasData(StyleSeed.Templates);
    }
}
