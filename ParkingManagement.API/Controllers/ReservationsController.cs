using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Commands;
using ParkingManagement.Application.Handlers;

namespace ParkingManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly CreateReservationHandler _handler;

    public ReservationsController(CreateReservationHandler handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// Crea una nueva reserva de estacionamiento
    /// </summary>
    [HttpPost("create")]
    public async Task<IActionResult> CreateReservation([FromBody] CreateReservationCommand command)
    {
        if (command == null || command.ParkingSpaceId <= 0)
            return BadRequest("Datos de reserva inválidos");

        bool result = await _handler.Handle(command);

        if (result)
            return Ok(new { Message = "Reserva creada exitosamente", ParkingSpaceId = command.ParkingSpaceId });

        return BadRequest("No se pudo crear la reserva. El espacio ya está ocupado en ese horario.");
    }

    /// <summary>
    /// Endpoint de salud (para verificar que la API está corriendo)
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { Status = "Healthy", Time = DateTime.UtcNow });
    }
}