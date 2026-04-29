using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Queries;
using MediatR;

namespace ParkingManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParkingSpacesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ParkingSpacesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableSpaces([FromQuery] DateTime startTime, [FromQuery] DateTime endTime)
    {
        var query = new GetAvailableSpacesQuery { StartTime = startTime, EndTime = endTime };
        var result = await _mediator.Send(query);

        return Ok(result);
    }
}
