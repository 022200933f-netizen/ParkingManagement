using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.Queries;
using ParkingManagement.Infrastructure.Data;
using MediatR;

namespace ParkingManagement.Application.Handlers;

public class GetAvailableSpacesHandler : IRequestHandler<GetAvailableSpacesQuery, IEnumerable<ParkingSpaceDTO>>
{
    private readonly ParkingDbContext _context;

    public GetAvailableSpacesHandler(ParkingDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ParkingSpaceDTO>> Handle(GetAvailableSpacesQuery query, CancellationToken cancellationToken)
    {
        if (query.StartTime >= query.EndTime)
            return Enumerable.Empty<ParkingSpaceDTO>();

        var availableSpaces = await _context.ParkingSpaces
            .Where(space => !space.Reservations.Any(res => 
                res.StartTime < query.EndTime && query.StartTime < res.EndTime))
            .Select(space => new ParkingSpaceDTO
            {
                Id = space.Id,
                Code = space.Code
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return availableSpaces;
    }
}
