namespace MaintenanceApi.Dtos.Reports;

public class TechnicianWorkloadDto
{
    public int TechnicianId { get; set; }
    public string? FullName { get; set; }
    public string? Specialty { get; set; }
    public int ActiveRequests { get; set; }
    public int VisitsLastMonth { get; set; }
    public decimal TotalVisitCost { get; set; }
}
