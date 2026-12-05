namespace MaintenanceApi.Dtos.Reports;

public class PropertySummaryDto
{
    public int PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public string? City { get; set; }
    public int OpenRequests { get; set; }
    public int AssignedRequests { get; set; }
    public int InProgressRequests { get; set; }
    public int ClosedRequests { get; set; }
    public int CancelledRequests { get; set; }
    public decimal? AvgResolutionHours { get; set; }
    public decimal TotalVisitCost { get; set; }
}
