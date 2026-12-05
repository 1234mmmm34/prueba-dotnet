using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.Properties;

public record UnitWithTenantDto(
    int UnitId,
    string Number,
    int Floor,
    UnitType Type,
    CurrentTenantDto? CurrentTenant);
