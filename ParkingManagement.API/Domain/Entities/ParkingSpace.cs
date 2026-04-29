namespace ParkingManagement.Domain.Entities;

public class ParkingSpace
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;

    // Relación con reservas (el estado de ocupación se deriva de aquí)
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}