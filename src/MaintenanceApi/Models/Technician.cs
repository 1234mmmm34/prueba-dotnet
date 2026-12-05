namespace MaintenanceApi.Models;

public class Technician
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public Specialty Specialty { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<MaintenanceRequest> MaintenanceRequests { get; set; } = new List<MaintenanceRequest>();
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
