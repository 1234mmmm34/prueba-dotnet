namespace MaintenanceApi.Dtos.Properties;

public record PropertyUnitsDto(
    int PropertyId,
    string PropertyName,
    string City,
    IReadOnlyList<UnitWithTenantDto> Units);
