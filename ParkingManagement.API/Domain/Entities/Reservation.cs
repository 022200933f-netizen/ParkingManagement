namespace ParkingManagement.Domain.Entities;

public class Reservation
{
    public int Id { get; set; }
    
    public int ParkingSpaceId { get; set; }
    public ParkingSpace ParkingSpace { get; set; } = null!;

    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsOverlapping(DateTime start, DateTime end)
    {
        return StartTime < end && start < EndTime;
    }
}
