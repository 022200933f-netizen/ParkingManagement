namespace ParkingManagement.Domain.Events;

public class SpaceReservedEvent
{
    public int ParkingSpaceId { get; set; }
    public string VehiclePlate { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;
}