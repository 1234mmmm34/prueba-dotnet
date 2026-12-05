namespace MaintenanceApi.Models;

public class MaintenanceRequest
{
    public int Id { get; set; }
    public int UnitId { get; set; }
    public int TenantId { get; set; }
    public int? TechnicianId { get; set; }
    public RequestCategory Category { get; set; }
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Abierta;
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public Unit Unit { get; set; } = null!;
    public Tenant Tenant { get; set; } = null!;
    public Technician? Technician { get; set; }
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
