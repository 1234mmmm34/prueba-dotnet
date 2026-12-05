namespace MaintenanceApi.Dtos.Tenants;

public record TenantHistoryDto(
    int TenantId,
    string FullName,
    string Email,
    string Phone,
    IReadOnlyList<TenantLeaseDto> Leases,
    IReadOnlyList<TenantRequestDto> Requests);
