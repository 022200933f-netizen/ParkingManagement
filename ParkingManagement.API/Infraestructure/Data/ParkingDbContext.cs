using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Infrastructure.Data;

public class ParkingDbContext : DbContext
{
    public DbSet<ParkingSpace> ParkingSpaces { get; set; } = null!;

    public ParkingDbContext(DbContextOptions<ParkingDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Datos de ejemplo
        modelBuilder.Entity<ParkingSpace>().HasData(
            new ParkingSpace { Id = 1, Code = "A-101", IsOccupied = false },
            new ParkingSpace { Id = 2, Code = "A-102", IsOccupied = false },
            new ParkingSpace { Id = 3, Code = "B-201", IsOccupied = false },
            new ParkingSpace { Id = 4, Code = "B-202", IsOccupied = true, OccupiedUntil = DateTime.UtcNow.AddHours(3) }
        );
    }
}