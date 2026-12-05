using System.ComponentModel.DataAnnotations;

namespace MaintenanceApi.Dtos.Visits;

public class CreateVisitDto
{
    [Required(ErrorMessage = "visitDate es obligatoria.")]
    public DateTimeOffset? VisitDate { get; set; }

    [StringLength(1000, ErrorMessage = "notes no puede exceder 1000 caracteres.")]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "cost es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "cost no puede ser negativo.")]
    public decimal? Cost { get; set; }
}
