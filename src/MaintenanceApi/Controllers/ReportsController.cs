using MaintenanceApi.Dtos.Reports;
using MaintenanceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace MaintenanceApi.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController(ReportService service) : ControllerBase
{
    [HttpGet("properties-summary")]
    [ProducesResponseType<List<PropertySummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<PropertySummaryDto>>> GetPropertiesSummary([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        return Ok(await service.GetPropertiesSummaryAsync(from, to));
    }

    [HttpGet("technicians-workload")]
    [ProducesResponseType<List<TechnicianWorkloadDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TechnicianWorkloadDto>>> GetTechniciansWorkload()
    {
        return Ok(await service.GetTechniciansWorkloadAsync());
    }
}
