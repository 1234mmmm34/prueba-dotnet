namespace MaintenanceApi.Dtos.Tenants;

public record TenantLeaseDto(
    int LeaseId,
    int PropertyId,
    string PropertyName,
    int UnitId,
    string UnitNumber,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal MonthlyRent,
    bool IsActive);
