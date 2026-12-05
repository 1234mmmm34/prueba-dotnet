using MaintenanceApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MaintenanceApi.Data.Configurations;

public class MaintenanceRequestConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
{
    public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
    {
        builder.ToTable("MaintenanceRequests");

        builder.Property(r => r.Description).HasMaxLength(1000).IsRequired();
        builder.Property(r => r.Status).IsConcurrencyToken();
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(r => r.Unit)
            .WithMany(u => u.MaintenanceRequests)
            .HasForeignKey(r => r.UnitId);

        builder.HasOne(r => r.Tenant)
            .WithMany(t => t.MaintenanceRequests)
            .HasForeignKey(r => r.TenantId);

        builder.HasOne(r => r.Technician)
            .WithMany(t => t.MaintenanceRequests)
            .HasForeignKey(r => r.TechnicianId)
            .IsRequired(false);
    }
}
