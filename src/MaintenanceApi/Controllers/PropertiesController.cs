using MaintenanceApi.Dtos.Properties;
using MaintenanceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace MaintenanceApi.Controllers;

[ApiController]
[Route("api/properties")]
[Produces("application/json")]
public class PropertiesController(PropertyService service) : ControllerBase
{
    [HttpGet("{id:int}/units")]
    [ProducesResponseType<PropertyUnitsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PropertyUnitsDto>> GetUnits(int id)
    {
        return Ok(await service.GetUnitsAsync(id));
    }
}
