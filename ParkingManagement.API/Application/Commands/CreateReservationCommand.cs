namespace ParkingManagement.Application.Commands;

public class CreateReservationCommand
{
    public int ParkingSpaceId { get; set; }
    public string VehiclePlate { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}