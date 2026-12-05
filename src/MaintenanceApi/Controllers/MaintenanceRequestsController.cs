using MaintenanceApi.Dtos.Common;
using MaintenanceApi.Dtos.MaintenanceRequests;
using MaintenanceApi.Dtos.Visits;
using MaintenanceApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace MaintenanceApi.Controllers;

[ApiController]
[Route("api/maintenance-requests")]
[Produces("application/json")]
public class MaintenanceRequestsController(MaintenanceRequestService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<MaintenanceRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceRequestDto>> Create(CreateMaintenanceRequestDto dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<MaintenanceRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceRequestDto>> GetById(int id)
    {
        return Ok(await service.GetByIdAsync(id));
    }

    [HttpGet]
    [ProducesResponseType<PagedResult<MaintenanceRequestListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<MaintenanceRequestListItemDto>>> GetPaged([FromQuery] MaintenanceRequestFilterDto filter)
    {
        var (items, total) = await service.GetPagedAsync(filter);
        var totalPages = (int)Math.Ceiling(total / (double)filter.PageSize);
        return Ok(new PagedResult<MaintenanceRequestListItemDto>(items, filter.Page, filter.PageSize, total, totalPages));
    }

    [HttpPost("{id:int}/visits")]
    [ProducesResponseType<VisitDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VisitDto>> AddVisit(int id, CreateVisitDto dto)
    {
        var visit = await service.AddVisitAsync(id, dto);
        return CreatedAtAction(nameof(GetById), new { id }, visit);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<MaintenanceRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceRequestDto>> ChangeStatus(int id, ChangeStatusDto dto)
    {
        return Ok(await service.ChangeStatusAsync(id, dto));
    }
}
