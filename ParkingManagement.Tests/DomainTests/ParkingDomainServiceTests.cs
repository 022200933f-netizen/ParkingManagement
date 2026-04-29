using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Infrastructure.Services;
using FluentAssertions;

namespace ParkingManagement.Tests.DomainTests;

public class ParkingDomainServiceTests
{
    private readonly ParkingDbContext _context;
    private readonly ParkingDomainService _service;

    public ParkingDomainServiceTests()
    {
        var options = new DbContextOptionsBuilder<ParkingDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ParkingDbContext(options);
        _service = new ParkingDomainService(_context);
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_ShouldReturnTrue_WhenNoReservationsExist()
    {
        // Arrange
        int spaceId = 1;
        var start = DateTime.Now;
        var end = start.AddHours(1);

        // Act
        var result = await _service.IsSpaceAvailableAsync(spaceId, start, end);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_ShouldReturnFalse_WhenReservationOverlapsExactly()
    {
        // Arrange
        int spaceId = 1;
        var start = DateTime.Now;
        var end = start.AddHours(2);

        _context.Reservations.Add(new Reservation 
        { 
            ParkingSpaceId = spaceId, 
            StartTime = start, 
            EndTime = end,
            VehicleId = 1
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.IsSpaceAvailableAsync(spaceId, start, end);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_ShouldReturnFalse_WhenNewReservationStartsInsideExisting()
    {
        // Arrange
        int spaceId = 1;
        var existingStart = DateTime.Now;
        var existingEnd = existingStart.AddHours(2);
        
        var newStart = existingStart.AddHours(1);
        var newEnd = existingStart.AddHours(3);

        _context.Reservations.Add(new Reservation 
        { 
            ParkingSpaceId = spaceId, 
            StartTime = existingStart, 
            EndTime = existingEnd,
            VehicleId = 1
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.IsSpaceAvailableAsync(spaceId, newStart, newEnd);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_ShouldReturnFalse_WhenNewReservationIsInsideExisting()
    {
        // Arrange
        int spaceId = 1;
        var existingStart = DateTime.Now;
        var existingEnd = existingStart.AddHours(3);
        
        var newStart = existingStart.AddHours(1);
        var newEnd = existingStart.AddHours(2);

        _context.Reservations.Add(new Reservation 
        { 
            ParkingSpaceId = spaceId, 
            StartTime = existingStart, 
            EndTime = existingEnd,
            VehicleId = 1
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.IsSpaceAvailableAsync(spaceId, newStart, newEnd);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_ShouldReturnTrue_WhenReservationIsJustAfterExisting()
    {
        // Arrange
        int spaceId = 1;
        var existingStart = DateTime.Now;
        var existingEnd = existingStart.AddHours(1);
        
        var newStart = existingEnd; // Starts exactly when previous ends
        var newEnd = newStart.AddHours(1);

        _context.Reservations.Add(new Reservation 
        { 
            ParkingSpaceId = spaceId, 
            StartTime = existingStart, 
            EndTime = existingEnd,
            VehicleId = 1
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.IsSpaceAvailableAsync(spaceId, newStart, newEnd);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_ShouldReturnFalse_WhenNewReservationSpansExistingOne()
    {
        // Arrange
        int spaceId = 1;
        var existingStart = DateTime.Now.AddHours(1);
        var existingEnd = existingStart.AddHours(1);
        
        var newStart = existingStart.AddHours(-1);
        var newEnd = existingEnd.AddHours(1);

        _context.Reservations.Add(new Reservation 
        { 
            ParkingSpaceId = spaceId, 
            StartTime = existingStart, 
            EndTime = existingEnd,
            VehicleId = 1
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.IsSpaceAvailableAsync(spaceId, newStart, newEnd);

        // Assert
        result.Should().BeFalse();
    }
}
