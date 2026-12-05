using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.MaintenanceRequests;

public record MaintenanceRequestListItemDto(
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
    DateTime CreatedAt,
    DateTime? ClosedAt);
