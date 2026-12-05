using MaintenanceApi.Data;
using MaintenanceApi.Dtos.Properties;
using MaintenanceApi.Exceptions;
using MaintenanceApi.Rules;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceApi.Services;

public class PropertyService(ApplicationDbContext db, TimeProvider timeProvider)
{
    public async Task<PropertyUnitsDto> GetUnitsAsync(int propertyId)
    {
        var property = await db.Properties
            .AsNoTracking()
            .Where(p => p.Id == propertyId)
            .Select(p => new { p.Id, p.Name, p.City })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"No existe el edificio {propertyId}.");

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var isActive = LeaseRules.IsActiveOn(today);

        var units = await db.Units
            .AsNoTracking()
            .Where(u => u.PropertyId == propertyId)
            .OrderBy(u => u.Floor)
            .ThenBy(u => u.Number)
            .Select(u => new UnitWithTenantDto(
                u.Id,
                u.Number,
                u.Floor,
                u.Type,
                u.Leases
                    .AsQueryable()
                    .Where(isActive)
                    .Select(l => new CurrentTenantDto(
                        l.TenantId,
                        l.Tenant.FullName,
                        l.Tenant.Email,
                        l.Tenant.Phone,
                        l.Id,
                        l.StartDate,
                        l.EndDate,
                        l.MonthlyRent))
                    .FirstOrDefault()))
            .ToListAsync();

        return new PropertyUnitsDto(property.Id, property.Name, property.City, units);
    }
}
