using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Commands;
using MediatR;

namespace ParkingManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReservationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateReservation([FromBody] CreateReservationCommand command)
    {
        if (command == null || command.ParkingSpaceId <= 0)
            return BadRequest("Datos de reserva");

        bool result = await _mediator.Send(command);

        if (result)
            return Ok(new { Message = "Reserva creada", ParkingSpaceId = command.ParkingSpaceId });

        return BadRequest("No se pudo crear la reserva.");
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { Status = "Healthy", Time = DateTime.UtcNow });
    }
}
