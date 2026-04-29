using MediatR;

namespace ParkingManagement.Application.Queries;

public class GetAvailableSpacesQuery : IRequest<IEnumerable<ParkingSpaceDTO>>
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}

public class ParkingSpaceDTO
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
}
