using MaintenanceApi.Dtos.Tenants;
using MaintenanceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace MaintenanceApi.Controllers;

[ApiController]
[Route("api/tenants")]
[Produces("application/json")]
public class TenantsController(TenantService service) : ControllerBase
{
    [HttpGet("{id:int}/history")]
    [ProducesResponseType<TenantHistoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TenantHistoryDto>> GetHistory(int id)
    {
        return Ok(await service.GetHistoryAsync(id));
    }
}
