using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Services;
using ParkingManagement.Infrastructure.Data;

namespace ParkingManagement.Infrastructure.Services;

public class ParkingDomainService : IParkingDomainService
{
    private readonly ParkingDbContext _context;

    public ParkingDomainService(ParkingDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsSpaceAvailableAsync(int spaceId, DateTime startTime, DateTime endTime)
    {
        // Un espacio está disponible si NO existe ninguna reserva que se solape.
        // Condición de solapamiento: (Existente.Start < Nuevo.End) && (Existente.End > Nuevo.Start)
        bool hasOverlap = await _context.Reservations
            .AnyAsync(r => r.ParkingSpaceId == spaceId &&
                           r.StartTime < endTime && 
                           r.EndTime > startTime);

        return !hasOverlap;
    }
}
