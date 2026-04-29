using MediatR;

namespace ParkingManagement.Application.Commands;

public class CreateReservationCommand : IRequest<bool>
{
    public int ParkingSpaceId { get; set; }
    public string VehiclePlate { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}