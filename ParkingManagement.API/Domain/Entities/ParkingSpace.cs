namespace ParkingManagement.Domain.Entities;

public class ParkingSpace
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;  // Ejemplo: "A-101"
    public bool IsOccupied { get; set; } = false;
    public DateTime? OccupiedUntil { get; set; }
}