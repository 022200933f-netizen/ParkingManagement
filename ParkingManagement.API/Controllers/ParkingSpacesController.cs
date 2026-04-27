using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkingManagement.Infrastructure.Data;

namespace ParkingManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParkingSpacesController : ControllerBase
{
    private readonly ParkingDbContext _context;

    public ParkingSpacesController(ParkingDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Obtiene los espacios de estacionamiento disponibles
    /// </summary>
    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableSpaces()
    {
        var availableSpaces = await _context.ParkingSpaces
            .Where(s => !s.IsOccupied || s.OccupiedUntil < DateTime.UtcNow)
            .ToListAsync();

        return Ok(availableSpaces);
    }
}