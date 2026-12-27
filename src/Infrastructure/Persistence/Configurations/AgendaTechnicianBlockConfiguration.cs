using MediCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCore.Infrastructure.Persistence.Configurations;

public class AgendaTechnicianBlockConfiguration : IEntityTypeConfiguration<AgendaTechnicianBlock>
{
    public void Configure(EntityTypeBuilder<AgendaTechnicianBlock> builder)
    {
        builder.ToTable("AgendaTechnicianBlocks");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.AgendaTechnicianId).IsRequired();
        builder.Property(b => b.DayOfWeek).IsRequired();
        builder.Property(b => b.Start).IsRequired();
        builder.Property(b => b.End).IsRequired();

        builder.HasIndex(b => new { b.AgendaTechnicianId, b.DayOfWeek, b.Start, b.End }).IsUnique();
    }
}
