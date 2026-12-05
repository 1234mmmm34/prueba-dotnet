using MaintenanceApi.Dtos.Visits;
using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.MaintenanceRequests;

public record MaintenanceRequestDto(
    int Id,
    int PropertyId,
    string PropertyName,
    int UnitId,
    string UnitNumber,
    int TenantId,
    string TenantName,
    int? TechnicianId,
    string? TechnicianName,
    RequestCategory Category,
    RequestPriority Priority,
    RequestStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    IReadOnlyList<VisitDto> Visits);
