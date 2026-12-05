using System.ComponentModel.DataAnnotations;
using MaintenanceApi.Models;

namespace MaintenanceApi.Dtos.MaintenanceRequests;

public class ChangeStatusDto
{
    [Required(ErrorMessage = "status es obligatorio: Asignada, EnProgreso, Cerrada o Cancelada.")]
    public RequestStatus? Status { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "technicianId debe ser un identificador válido.")]
    public int? TechnicianId { get; set; }
}
