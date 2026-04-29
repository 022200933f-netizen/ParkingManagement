namespace ParkingManagement.Domain.Entities;

public class Vehicle
{
    public int Id { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;

    // Relación con reservas
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
