using MaintenanceApi.Dtos.Reports;
using MaintenanceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceApi.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<PropertySummaryDto> PropertySummaries => Set<PropertySummaryDto>();
    public DbSet<TechnicianWorkloadDto> TechnicianWorkloads => Set<TechnicianWorkloadDto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.Entity<PropertySummaryDto>().HasNoKey().ToView(null);
        modelBuilder.Entity<TechnicianWorkloadDto>().HasNoKey().ToView(null);

        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<UnitType>().HaveConversion<SpanishEnumConverter<UnitType>>().HaveMaxLength(20);
        configurationBuilder.Properties<Specialty>().HaveConversion<SpanishEnumConverter<Specialty>>().HaveMaxLength(20);
        configurationBuilder.Properties<RequestCategory>().HaveConversion<SpanishEnumConverter<RequestCategory>>().HaveMaxLength(20);
        configurationBuilder.Properties<RequestPriority>().HaveConversion<SpanishEnumConverter<RequestPriority>>().HaveMaxLength(10);
        configurationBuilder.Properties<RequestStatus>().HaveConversion<SpanishEnumConverter<RequestStatus>>().HaveMaxLength(15);
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }
}
