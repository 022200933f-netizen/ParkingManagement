using FluentAssertions;
using MockQueryable.Moq;
using Moq;
using ParkingManagement.Application.Commands;
using ParkingManagement.Application.Handlers;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Services;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Tests.IntegrationMocks;

namespace ParkingManagement.Tests.Tests.Handlers;

public class CreateReservationHandlerTests
{
    private readonly Mock<ParkingDbContext> _contextMock;
    private readonly Mock<IParkingDomainService> _parkingDomainServiceMock;
    private readonly CreateReservationHandler _handler;

    public CreateReservationHandlerTests()
    {
        _contextMock = DbContextMockExtensions.SetupMockContext();
        _parkingDomainServiceMock = new Mock<IParkingDomainService>();
        _handler = new CreateReservationHandler(_contextMock.Object, _parkingDomainServiceMock.Object);
    }

    [Fact]
    public async Task CreateReservation_WhenSpaceAvailable_ShouldCreateReservation()
    {
        var startTime = new DateTime(2026, 6, 5, 10, 0, 0, DateTimeKind.Utc);
        var endTime = startTime.AddHours(2);
        var command = new CreateReservationCommand
        {
            ParkingSpaceId = 1,
            VehiclePlate = "ABC-123",
            StartTime = startTime,
            EndTime = endTime
        };

        var vehicle = new Vehicle { Id = 7, Plate = command.VehiclePlate };
        var reservations = new List<Reservation>().AsQueryable().BuildMockDbSet();
        var outboxMessages = new List<OutboxMessage>().AsQueryable().BuildMockDbSet();

        _contextMock
            .Setup(context => context.GetSpaceForUpdateAsync(command.ParkingSpaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParkingSpace { Id = command.ParkingSpaceId, Code = "A-101" });

        _contextMock
            .Setup(context => context.Vehicles)
            .Returns(new List<Vehicle> { vehicle }.AsQueryable().BuildMockDbSet().Object);

        _contextMock
            .Setup(context => context.Reservations)
            .Returns(reservations.Object);

        _contextMock
            .Setup(context => context.OutboxMessages)
            .Returns(outboxMessages.Object);

        _parkingDomainServiceMock
            .Setup(service => service.IsSpaceAvailableAsync(command.ParkingSpaceId, startTime, endTime))
            .ReturnsAsync(true);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeTrue();
        reservations.Verify(set => set.Add(It.Is<Reservation>(reservation =>
            reservation.ParkingSpaceId == command.ParkingSpaceId &&
            reservation.VehicleId == vehicle.Id &&
            reservation.StartTime == startTime &&
            reservation.EndTime == endTime)), Times.Once);
        outboxMessages.Verify(set => set.Add(It.Is<OutboxMessage>(message =>
            message.Type == "SpaceReservedEvent" &&
            message.Content.Contains("\"ParkingSpaceId\":1") &&
            message.Content.Contains("\"VehicleId\":7"))), Times.Once);
        _contextMock.Verify(context => context.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateReservation_WhenScheduleOverlaps_ShouldNotCreateReservation()
    {
        var command = new CreateReservationCommand
        {
            ParkingSpaceId = 1,
            VehiclePlate = "ABC-123",
            StartTime = new DateTime(2026, 6, 5, 9, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 6, 5, 11, 0, 0, DateTimeKind.Utc)
        };

        var reservations = new List<Reservation>().AsQueryable().BuildMockDbSet();

        _contextMock
            .Setup(context => context.GetSpaceForUpdateAsync(command.ParkingSpaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParkingSpace { Id = command.ParkingSpaceId, Code = "A-101" });

        _contextMock
            .Setup(context => context.Reservations)
            .Returns(reservations.Object);

        _parkingDomainServiceMock
            .Setup(service => service.IsSpaceAvailableAsync(command.ParkingSpaceId, command.StartTime, command.EndTime))
            .ReturnsAsync(false);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeFalse();
        reservations.Verify(set => set.Add(It.IsAny<Reservation>()), Times.Never);
        _contextMock.Verify(context => context.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateReservation_WhenParkingSpaceDoesNotExist_ShouldReturnFalse()
    {
        var command = new CreateReservationCommand
        {
            ParkingSpaceId = 99,
            VehiclePlate = "ABC-123",
            StartTime = new DateTime(2026, 6, 5, 10, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 6, 5, 12, 0, 0, DateTimeKind.Utc)
        };

        _contextMock
            .Setup(context => context.GetSpaceForUpdateAsync(command.ParkingSpaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParkingSpace?)null);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeFalse();
        _parkingDomainServiceMock.Verify(service => service.IsSpaceAvailableAsync(
            It.IsAny<int>(),
            It.IsAny<DateTime>(),
            It.IsAny<DateTime>()), Times.Never);
        _contextMock.Verify(context => context.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateReservation_WhenVehicleDoesNotExist_ShouldCreateVehicle()
    {
        var command = new CreateReservationCommand
        {
            ParkingSpaceId = 1,
            VehiclePlate = "NEW-999",
            StartTime = new DateTime(2026, 6, 5, 10, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 6, 5, 12, 0, 0, DateTimeKind.Utc)
        };

        var vehicles = new List<Vehicle>().AsQueryable().BuildMockDbSet();

        _contextMock
            .Setup(context => context.GetSpaceForUpdateAsync(command.ParkingSpaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParkingSpace { Id = command.ParkingSpaceId });
        _contextMock.Setup(context => context.Vehicles).Returns(vehicles.Object);
        _contextMock.Setup(context => context.Reservations).Returns(new List<Reservation>().AsQueryable().BuildMockDbSet().Object);
        _contextMock.Setup(context => context.OutboxMessages).Returns(new List<OutboxMessage>().AsQueryable().BuildMockDbSet().Object);
        _parkingDomainServiceMock
            .Setup(service => service.IsSpaceAvailableAsync(command.ParkingSpaceId, command.StartTime, command.EndTime))
            .ReturnsAsync(true);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeTrue();
        vehicles.Verify(set => set.Add(It.Is<Vehicle>(vehicle => vehicle.Plate == command.VehiclePlate)), Times.Once);
        _contextMock.Verify(context => context.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task CreateReservation_WhenStartTimeIsAfterEndTime_ShouldReturnFalse()
    {
        var command = new CreateReservationCommand
        {
            ParkingSpaceId = 1,
            VehiclePlate = "ABC-123",
            StartTime = new DateTime(2026, 6, 5, 12, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 6, 5, 10, 0, 0, DateTimeKind.Utc)
        };

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeFalse();
        _contextMock.Verify(context => context.GetSpaceForUpdateAsync(
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
