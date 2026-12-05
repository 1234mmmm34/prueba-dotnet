using System.ComponentModel.DataAnnotations;
using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.MaintenanceRequests;

public class CreateMaintenanceRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "unitId debe ser un identificador válido.")]
    public int UnitId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "tenantId debe ser un identificador válido.")]
    public int TenantId { get; set; }

    [Required(ErrorMessage = "category es obligatoria: Plomería, Electricidad o General.")]
    public RequestCategory? Category { get; set; }

    [Required(ErrorMessage = "priority es obligatoria: Baja, Media, Alta o Urgente.")]
    public RequestPriority? Priority { get; set; }

    [Required(ErrorMessage = "description es obligatoria.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "description debe tener entre 5 y 1000 caracteres.")]
    public string Description { get; set; } = null!;
}
