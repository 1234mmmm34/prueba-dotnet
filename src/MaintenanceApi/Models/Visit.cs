namespace MaintenanceApi.Models;

public class Visit
{
    public int Id { get; set; }
    public int MaintenanceRequestId { get; set; }
    public int TechnicianId { get; set; }
    public DateTime VisitDate { get; set; }
    public string? Notes { get; set; }
    public decimal Cost { get; set; }

    public MaintenanceRequest MaintenanceRequest { get; set; } = null!;
    public Technician Technician { get; set; } = null!;
}
