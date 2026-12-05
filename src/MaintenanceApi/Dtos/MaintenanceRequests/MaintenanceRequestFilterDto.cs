using System.ComponentModel.DataAnnotations;
using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.MaintenanceRequests;

public class MaintenanceRequestFilterDto
{
    public RequestStatus? Status { get; set; }

    public RequestPriority? Priority { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "propertyId debe ser un identificador válido.")]
    public int? PropertyId { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "page debe ser mayor o igual a 1.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "pageSize debe estar entre 1 y 100.")]
    public int PageSize { get; set; } = 20;
}
