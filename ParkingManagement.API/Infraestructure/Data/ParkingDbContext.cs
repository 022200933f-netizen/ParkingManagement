using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Infrastructure.Data;

public class ParkingDbContext : DbContext
{
    public virtual DbSet<ParkingSpace> ParkingSpaces { get; set; } = null!;
    public virtual DbSet<Vehicle> Vehicles { get; set; } = null!;
    public virtual DbSet<Reservation> Reservations { get; set; } = null!;
    public virtual DbSet<OutboxMessage> OutboxMessages { get; set; } = null!;

    public virtual Task<ParkingSpace?> GetSpaceForUpdateAsync(int id, CancellationToken ct)
    {
        return ParkingSpaces
            .FromSqlRaw("SELECT * FROM ParkingSpaces WHERE Id = {0} FOR UPDATE", id)
            .FirstOrDefaultAsync(ct);
    }

    public ParkingDbContext(DbContextOptions<ParkingDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuraciones de entidad
        modelBuilder.Entity<Vehicle>()
            .HasIndex(v => v.Plate)
            .IsUnique();

        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.ParkingSpace)
            .WithMany(p => p.Reservations)
            .HasForeignKey(r => r.ParkingSpaceId);

        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.Vehicle)
            .WithMany(v => v.Reservations)
            .HasForeignKey(r => r.VehicleId);

        // Índice compuesto para optimización de consultas de disponibilidad y solapamiento
        modelBuilder.Entity<Reservation>()
            .HasIndex(r => new { r.ParkingSpaceId, r.StartTime, r.EndTime })
            .HasDatabaseName("IX_Reservation_AvailabilityCheck");

        // Datos de ejemplo
        modelBuilder.Entity<ParkingSpace>().HasData(
            new ParkingSpace { Id = 1, Code = "A-101" },
            new ParkingSpace { Id = 2, Code = "A-102" },
            new ParkingSpace { Id = 3, Code = "B-201" },
            new ParkingSpace { Id = 4, Code = "B-202" }
        );
    }
}