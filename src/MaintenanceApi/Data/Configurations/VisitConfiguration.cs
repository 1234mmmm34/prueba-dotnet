using MaintenanceApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaintenanceApi.Data.Configurations;

public class VisitConfiguration : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.ToTable("Visits");

        builder.Property(v => v.Notes).HasMaxLength(1000);

        builder.HasOne(v => v.MaintenanceRequest)
            .WithMany(r => r.Visits)
            .HasForeignKey(v => v.MaintenanceRequestId);

        builder.HasOne(v => v.Technician)
            .WithMany(t => t.Visits)
            .HasForeignKey(v => v.TechnicianId);
    }
}
