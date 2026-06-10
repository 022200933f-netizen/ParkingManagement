using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Infrastructure.Services;

namespace ParkingManagement.Tests.Tests.Domain;

public class ParkingDomainServiceTests
{
    private readonly ParkingDbContext _context;
    private readonly ParkingDomainService _service;

    public ParkingDomainServiceTests()
    {
        var options = new DbContextOptionsBuilder<ParkingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ParkingDbContext(options);
        _service = new ParkingDomainService(_context);
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_WhenReservationStartsAtExistingEnd_ShouldReturnTrue()
    {
        var spaceId = 1;
        await AddReservation(spaceId, "2026-06-05T08:00:00Z", "2026-06-05T10:00:00Z");

        var result = await _service.IsSpaceAvailableAsync(
            spaceId,
            DateTime.Parse("2026-06-05T10:00:00Z").ToUniversalTime(),
            DateTime.Parse("2026-06-05T12:00:00Z").ToUniversalTime());

        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_WhenReservationOverlapsExisting_ShouldReturnFalse()
    {
        var spaceId = 1;
        await AddReservation(spaceId, "2026-06-05T08:00:00Z", "2026-06-05T10:00:00Z");

        var result = await _service.IsSpaceAvailableAsync(
            spaceId,
            DateTime.Parse("2026-06-05T09:00:00Z").ToUniversalTime(),
            DateTime.Parse("2026-06-05T11:00:00Z").ToUniversalTime());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_WhenReservationIsContainedInsideExisting_ShouldReturnFalse()
    {
        var spaceId = 1;
        await AddReservation(spaceId, "2026-06-05T08:00:00Z", "2026-06-05T12:00:00Z");

        var result = await _service.IsSpaceAvailableAsync(
            spaceId,
            DateTime.Parse("2026-06-05T09:00:00Z").ToUniversalTime(),
            DateTime.Parse("2026-06-05T10:00:00Z").ToUniversalTime());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_WhenNoReservationsExist_ShouldReturnTrue()
    {
        var result = await _service.IsSpaceAvailableAsync(
            1,
            DateTime.Parse("2026-06-05T08:00:00Z").ToUniversalTime(),
            DateTime.Parse("2026-06-05T10:00:00Z").ToUniversalTime());

        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsSpaceAvailableAsync_WhenReservationSpansExisting_ShouldReturnFalse()
    {
        var spaceId = 1;
        await AddReservation(spaceId, "2026-06-05T08:00:00Z", "2026-06-05T10:00:00Z");

        var result = await _service.IsSpaceAvailableAsync(
            spaceId,
            DateTime.Parse("2026-06-05T07:00:00Z").ToUniversalTime(),
            DateTime.Parse("2026-06-05T11:00:00Z").ToUniversalTime());

        result.Should().BeFalse();
    }

    private async Task AddReservation(int parkingSpaceId, string startTime, string endTime)
    {
        _context.Reservations.Add(new Reservation
        {
            ParkingSpaceId = parkingSpaceId,
            VehicleId = 1,
            StartTime = DateTime.Parse(startTime).ToUniversalTime(),
            EndTime = DateTime.Parse(endTime).ToUniversalTime()
        });

        await _context.SaveChangesAsync();
    }
}
