namespace MaintenanceApi.Dtos.Properties;

public record CurrentTenantDto(
    int TenantId,
    string FullName,
    string Email,
    string Phone,
    int LeaseId,
    DateOnly LeaseStartDate,
    DateOnly? LeaseEndDate,
    decimal MonthlyRent);
