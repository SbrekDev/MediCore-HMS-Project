using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class AgendaProfessionalBlockConfiguration : IEntityTypeConfiguration<AgendaProfessionalBlock>
{
    public void Configure(EntityTypeBuilder<AgendaProfessionalBlock> builder)
    {
        builder.ToTable("AgendaProfessionalBlocks");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.AgendaProfessionalId).IsRequired();
        builder.Property(b => b.DayOfWeek).IsRequired();
        builder.Property(b => b.Start).IsRequired();
        builder.Property(b => b.End).IsRequired();

        builder.HasIndex(b => new { b.AgendaProfessionalId, b.DayOfWeek, b.Start, b.End }).IsUnique();
    }
}
