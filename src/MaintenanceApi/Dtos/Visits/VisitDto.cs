namespace MaintenanceApi.Dtos.Visits;

public record VisitDto(
    int Id,
    int MaintenanceRequestId,
    int TechnicianId,
    string TechnicianName,
    DateTime VisitDate,
    string? Notes,
    decimal Cost);
