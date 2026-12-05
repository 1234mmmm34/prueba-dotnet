using MaintenanceApi.Data;
using MaintenanceApi.Dtos.Reports;
using MaintenanceApi.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceApi.Services;

public class ReportService(ApplicationDbContext db)
{
    public async Task<List<PropertySummaryDto>> GetPropertiesSummaryAsync(DateOnly? from, DateOnly? to)
    {
        if (from is not null && to is not null && from > to)
        {
            throw new InvalidRequestException("La fecha 'from' no puede ser posterior a 'to'.");
        }

        return await db.PropertySummaries
            .FromSql($"EXEC dbo.usp_GetPropertiesSummary @From = {from}, @To = {to}")
            .ToListAsync();
    }

    public async Task<List<TechnicianWorkloadDto>> GetTechniciansWorkloadAsync()
    {
        return await db.TechnicianWorkloads
            .FromSql($"EXEC dbo.usp_GetTechniciansWorkload")
            .ToListAsync();
    }
}
