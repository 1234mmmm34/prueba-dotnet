using MaintenanceApi.Data;
using MaintenanceApi.Dtos.MaintenanceRequests;
using MaintenanceApi.Dtos.Visits;
using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;
using MaintenanceApi.Rules;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceApi.Services;

public class MaintenanceRequestService(
    ApplicationDbContext db,
    TimeProvider timeProvider,
    ILogger<MaintenanceRequestService> logger)
{
    public async Task<MaintenanceRequestDto> CreateAsync(CreateMaintenanceRequestDto dto)
    {
        if (!await db.Units.AnyAsync(u => u.Id == dto.UnitId))
        {
            throw new NotFoundException($"No existe la unidad {dto.UnitId}.");
        }

        if (!await db.Tenants.AnyAsync(t => t.Id == dto.TenantId))
        {
            throw new NotFoundException($"No existe el inquilino {dto.TenantId}.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        var activeLeaseTenantIds = await db.Leases
            .Where(l => l.UnitId == dto.UnitId)
            .Where(LeaseRules.IsActiveOn(today))
            .Select(l => l.TenantId)
            .ToListAsync();

        LeaseRules.EnsureTenantCanReport(activeLeaseTenantIds, dto.TenantId);

        var request = new MaintenanceRequest
        {
            UnitId = dto.UnitId,
            TenantId = dto.TenantId,
            Category = dto.Category!.Value,
            Priority = dto.Priority!.Value,
            Status = RequestStatus.Abierta,
            Description = dto.Description.Trim(),
            CreatedAt = now
        };

        db.MaintenanceRequests.Add(request);
        await db.SaveChangesAsync();

        logger.LogInformation("Solicitud {RequestId} creada por el inquilino {TenantId} en la unidad {UnitId}",
            request.Id, request.TenantId, request.UnitId);

        return await GetByIdAsync(request.Id);
    }

    public async Task<MaintenanceRequestDto> ChangeStatusAsync(int id, ChangeStatusDto dto)
    {
        var target = dto.Status!.Value;

        if (dto.TechnicianId is not null && target != RequestStatus.Asignada)
        {
            throw new InvalidRequestException("technicianId solo se envía al cambiar el estado a 'Asignada'.");
        }

        if (dto.TechnicianId is null && target == RequestStatus.Asignada)
        {
            throw new InvalidRequestException("Para asignar la solicitud se requiere technicianId.");
        }

        var request = await db.MaintenanceRequests.FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NotFoundException($"No existe la solicitud {id}.");

        Technician? technician = null;
        if (dto.TechnicianId is int technicianId)
        {
            technician = await db.Technicians.FirstOrDefaultAsync(t => t.Id == technicianId)
                ?? throw new NotFoundException($"No existe el técnico {technicianId}.");
        }

        var visitCount = target == RequestStatus.Cerrada
            ? await db.Visits.CountAsync(v => v.MaintenanceRequestId == id)
            : 0;

        var previous = request.Status;
        RequestStatusRules.ValidateTransition(previous, target, technician, visitCount);

        request.Status = target;

        if (target == RequestStatus.Asignada)
        {
            request.TechnicianId = technician!.Id;
        }

        if (target == RequestStatus.Cerrada)
        {
            request.ClosedAt = timeProvider.GetUtcNow().UtcDateTime;
        }

        await db.SaveChangesAsync();

        logger.LogInformation("Solicitud {RequestId} cambió de {PreviousStatus} a {NewStatus}", id, previous, target);

        return await GetByIdAsync(id);
    }

    public async Task<VisitDto> AddVisitAsync(int requestId, CreateVisitDto dto)
    {
        var visitDate = dto.VisitDate!.Value.UtcDateTime;
        var cost = dto.Cost!.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (visitDate > now.AddMinutes(5))
        {
            throw new InvalidRequestException("La fecha de la visita no puede estar en el futuro.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var request = await db.MaintenanceRequests
            .FromSql($"SELECT * FROM dbo.MaintenanceRequests WITH (UPDLOCK, ROWLOCK) WHERE Id = {requestId}")
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"No existe la solicitud {requestId}.");

        VisitRules.ValidateNewVisit(request.Status, request.CreatedAt, visitDate, cost);

        var visit = new Visit
        {
            MaintenanceRequestId = request.Id,
            TechnicianId = request.TechnicianId!.Value,
            VisitDate = visitDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
            Cost = cost
        };

        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        logger.LogInformation("Visita {VisitId} registrada en la solicitud {RequestId} con costo {Cost}",
            visit.Id, requestId, visit.Cost);

        return await db.Visits
            .AsNoTracking()
            .Where(v => v.Id == visit.Id)
            .Select(v => new VisitDto(v.Id, v.MaintenanceRequestId, v.TechnicianId, v.Technician.FullName, v.VisitDate, v.Notes, v.Cost))
            .FirstAsync();
    }

    public async Task<MaintenanceRequestDto> GetByIdAsync(int id)
    {
        return await db.MaintenanceRequests
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new MaintenanceRequestDto(
                r.Id,
                r.Unit.PropertyId,
                r.Unit.Property.Name,
                r.UnitId,
                r.Unit.Number,
                r.TenantId,
                r.Tenant.FullName,
                r.TechnicianId,
                r.Technician != null ? r.Technician.FullName : null,
                r.Category,
                r.Priority,
                r.Status,
                r.Description,
                r.CreatedAt,
                r.ClosedAt,
                r.Visits
                    .OrderBy(v => v.VisitDate)
                    .Select(v => new VisitDto(v.Id, v.MaintenanceRequestId, v.TechnicianId, v.Technician.FullName, v.VisitDate, v.Notes, v.Cost))
                    .ToList()))
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"No existe la solicitud {id}.");
    }

    public async Task<(List<MaintenanceRequestListItemDto> Items, int Total)> GetPagedAsync(MaintenanceRequestFilterDto filter)
    {
        if (filter.From is not null && filter.To is not null && filter.From > filter.To)
        {
            throw new InvalidRequestException("La fecha 'from' no puede ser posterior a 'to'.");
        }

        var query = db.MaintenanceRequests.AsNoTracking().AsQueryable();

        if (filter.Status is RequestStatus status)
        {
            query = query.Where(r => r.Status == status);
        }

        if (filter.Priority is RequestPriority priority)
        {
            query = query.Where(r => r.Priority == priority);
        }

        if (filter.PropertyId is int propertyId)
        {
            query = query.Where(r => r.Unit.PropertyId == propertyId);
        }

        if (filter.From is DateOnly from)
        {
            var fromDate = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(r => r.CreatedAt >= fromDate);
        }

        if (filter.To is DateOnly to)
        {
            var toExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(r => r.CreatedAt < toExclusive);
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new MaintenanceRequestListItemDto(
                r.Id,
                r.Unit.PropertyId,
                r.Unit.Property.Name,
                r.UnitId,
                r.Unit.Number,
                r.TenantId,
                r.Tenant.FullName,
                r.TechnicianId,
                r.Technician != null ? r.Technician.FullName : null,
                r.Category,
                r.Priority,
                r.Status,
                r.CreatedAt,
                r.ClosedAt))
            .ToListAsync();

        return (items, total);
    }
}
