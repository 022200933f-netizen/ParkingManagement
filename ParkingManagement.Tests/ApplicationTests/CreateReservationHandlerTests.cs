using Moq;
using ParkingManagement.Application.Commands;
using ParkingManagement.Application.Handlers;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Services;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Tests.IntegrationMocks;
using MockQueryable.Moq;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ParkingManagement.Tests.ApplicationTests;

public class CreateReservationHandlerTests
{
    private readonly Mock<ParkingDbContext> _mockContext;
    private readonly Mock<IParkingDomainService> _mockParkingService;
    private readonly CreateReservationHandler _handler;

    public CreateReservationHandlerTests()
    {
        _mockContext = DbContextMockExtensions.SetupMockContext();
        _mockParkingService = new Mock<IParkingDomainService>();
        _handler = new CreateReservationHandler(_mockContext.Object, _mockParkingService.Object);
    }

    [Fact]
    public async Task Handle_ShouldReturnTrue_WhenSpaceIsAvailableAndVehicleExists()
    {
        // Arrange
        var command = new CreateReservationCommand 
        { 
            ParkingSpaceId = 1, 
            VehiclePlate = "ABC-123", 
            StartTime = DateTime.Now.AddHours(1), 
            EndTime = DateTime.Now.AddHours(2) 
        };

        var space = new ParkingSpace { Id = 1, Code = "A-1" };
        var vehicle = new Vehicle { Id = 1, Plate = "ABC-123" };

        _mockContext.Setup(c => c.GetSpaceForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(space);

        var vehicles = new List<Vehicle> { vehicle }.AsQueryable().BuildMockDbSet();
        _mockContext.Setup(c => c.Vehicles).Returns(vehicles.Object);

        var reservations = new List<Reservation>().AsQueryable().BuildMockDbSet();
        _mockContext.Setup(c => c.Reservations).Returns(reservations.Object);

        var outbox = new List<OutboxMessage>().AsQueryable().BuildMockDbSet();
        _mockContext.Setup(c => c.OutboxMessages).Returns(outbox.Object);

        _mockParkingService.Setup(s => s.IsSpaceAvailableAsync(1, command.StartTime, command.EndTime))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        _mockContext.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce());
    }

    [Fact]
    public async Task Handle_ShouldReturnFalse_WhenSpaceDoesNotExist()
    {
        // Arrange
        var command = new CreateReservationCommand { ParkingSpaceId = 99, StartTime = DateTime.Now, EndTime = DateTime.Now.AddHours(1) };
        
        _mockContext.Setup(c => c.GetSpaceForUpdateAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParkingSpace?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ShouldReturnFalse_WhenSpaceIsNotAvailable()
    {
        // Arrange
        var command = new CreateReservationCommand { ParkingSpaceId = 1, StartTime = DateTime.Now, EndTime = DateTime.Now.AddHours(1) };
        var space = new ParkingSpace { Id = 1 };

        _mockContext.Setup(c => c.GetSpaceForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(space);

        _mockParkingService.Setup(s => s.IsSpaceAvailableAsync(1, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ShouldCreateVehicle_WhenVehicleDoesNotExist()
    {
        // Arrange
        var command = new CreateReservationCommand 
        { 
            ParkingSpaceId = 1, 
            VehiclePlate = "NEW-999", 
            StartTime = DateTime.Now.AddHours(1), 
            EndTime = DateTime.Now.AddHours(2) 
        };

        var space = new ParkingSpace { Id = 1 };
        _mockContext.Setup(c => c.GetSpaceForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(space);

        // Mock empty vehicles list
        var vehicles = new List<Vehicle>().AsQueryable().BuildMockDbSet();
        _mockContext.Setup(c => c.Vehicles).Returns(vehicles.Object);
        
        _mockContext.Setup(c => c.Reservations).Returns(new List<Reservation>().AsQueryable().BuildMockDbSet().Object);
        _mockContext.Setup(c => c.OutboxMessages).Returns(new List<OutboxMessage>().AsQueryable().BuildMockDbSet().Object);

        _mockParkingService.Setup(s => s.IsSpaceAvailableAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        vehicles.Verify(v => v.Add(It.Is<Vehicle>(v => v.Plate == "NEW-999")), Times.Once());
    }

    [Fact]
    public async Task Handle_ShouldReuseVehicle_WhenVehicleExists()
    {
        // Arrange
        var command = new CreateReservationCommand 
        { 
            ParkingSpaceId = 1, 
            VehiclePlate = "EXISTING-123", 
            StartTime = DateTime.Now.AddHours(1), 
            EndTime = DateTime.Now.AddHours(2) 
        };

        var space = new ParkingSpace { Id = 1 };
        _mockContext.Setup(c => c.GetSpaceForUpdateAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(space);

        var existingVehicle = new Vehicle { Id = 5, Plate = "EXISTING-123" };
        var vehicles = new List<Vehicle> { existingVehicle }.AsQueryable().BuildMockDbSet();
        _mockContext.Setup(c => c.Vehicles).Returns(vehicles.Object);
        
        _mockContext.Setup(c => c.Reservations).Returns(new List<Reservation>().AsQueryable().BuildMockDbSet().Object);
        _mockContext.Setup(c => c.OutboxMessages).Returns(new List<OutboxMessage>().AsQueryable().BuildMockDbSet().Object);

        _mockParkingService.Setup(s => s.IsSpaceAvailableAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        vehicles.Verify(v => v.Add(It.IsAny<Vehicle>()), Times.Never());
    }

    [Fact]
    public async Task Handle_ShouldReturnFalse_WhenStartTimeIsAfterEndTime()
    {
        // Arrange
        var command = new CreateReservationCommand 
        { 
            ParkingSpaceId = 1, 
            StartTime = DateTime.Now.AddHours(2), 
            EndTime = DateTime.Now.AddHours(1) 
        };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ShouldCorrectlySerializeOutboxContent()
    {
        // Arrange
        var startTime = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        var endTime = startTime.AddHours(1);
        var command = new CreateReservationCommand 
        { 
            ParkingSpaceId = 5, 
            VehiclePlate = "JSON-TEST", 
            StartTime = startTime, 
            EndTime = endTime 
        };

        _mockContext.Setup(c => c.GetSpaceForUpdateAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParkingSpace { Id = 5 });

        _mockContext.Setup(c => c.Vehicles).Returns(new List<Vehicle> { new Vehicle { Id = 10, Plate = "JSON-TEST" } }.AsQueryable().BuildMockDbSet().Object);
        _mockContext.Setup(c => c.Reservations).Returns(new List<Reservation>().AsQueryable().BuildMockDbSet().Object);
        
        OutboxMessage? capturedMessage = null;
        var outboxSet = new List<OutboxMessage>().AsQueryable().BuildMockDbSet();
        outboxSet.Setup(o => o.Add(It.IsAny<OutboxMessage>()))
                 .Callback<OutboxMessage>(m => capturedMessage = m);
        
        _mockContext.Setup(c => c.OutboxMessages).Returns(outboxSet.Object);

        _mockParkingService.Setup(s => s.IsSpaceAvailableAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(true);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedMessage.Should().NotBeNull();
        capturedMessage!.Type.Should().Be("SpaceReservedEvent");
        
        var content = capturedMessage.Content;
        content.Should().Contain("\"ParkingSpaceId\":5");
        content.Should().Contain("\"VehicleId\":10");
        // Verificar que las fechas están presentes
        content.Should().Contain("2026-05-01");
    }
}
