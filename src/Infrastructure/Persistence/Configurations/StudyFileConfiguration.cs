using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class StudyFileConfiguration : IEntityTypeConfiguration<StudyFile>
{
    public void Configure(EntityTypeBuilder<StudyFile> builder)
    {
        builder.ToTable("StudyFiles");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.StudyId)
            .IsRequired();

        builder.Property(f => f.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(f => f.ContentType)
            .IsRequired()
            .HasMaxLength(127);

        builder.Property(f => f.SizeBytes)
            .IsRequired();

        builder.Property(f => f.StoragePath)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(f => f.StudyId);

        builder.HasOne<Study>()
            .WithMany(s => s.Files)
            .HasForeignKey(f => f.StudyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
