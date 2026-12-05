using MaintenanceApi.Data;
using MaintenanceApi.Dtos.Tenants;
using MaintenanceApi.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceApi.Services;

public class TenantService(ApplicationDbContext db, TimeProvider timeProvider)
{
    public async Task<TenantHistoryDto> GetHistoryAsync(int tenantId)
    {
        var tenant = await db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId)
            ?? throw new NotFoundException($"No existe el inquilino {tenantId}.");

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        var leases = await db.Leases
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId)
            .OrderByDescending(l => l.StartDate)
            .Select(l => new TenantLeaseDto(
                l.Id,
                l.Unit.PropertyId,
                l.Unit.Property.Name,
                l.UnitId,
                l.Unit.Number,
                l.StartDate,
                l.EndDate,
                l.MonthlyRent,
                l.StartDate <= today && (l.EndDate == null || l.EndDate >= today)))
            .ToListAsync();

        var requests = await db.MaintenanceRequests
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new TenantRequestDto(
                r.Id,
                r.Unit.Property.Name,
                r.Unit.Number,
                r.Category,
                r.Priority,
                r.Status,
                r.Description,
                r.CreatedAt,
                r.ClosedAt,
                r.Visits.Count(),
                r.Visits.Sum(v => (decimal?)v.Cost) ?? 0))
            .ToListAsync();

        return new TenantHistoryDto(tenant.Id, tenant.FullName, tenant.Email, tenant.Phone, leases, requests);
    }
}
