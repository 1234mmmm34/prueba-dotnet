using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.Tenants;

public record TenantRequestDto(
    int Id,
    string PropertyName,
    string UnitNumber,
    RequestCategory Category,
    RequestPriority Priority,
    RequestStatus Status,
    string Description,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    int VisitCount,
    decimal TotalVisitCost);
