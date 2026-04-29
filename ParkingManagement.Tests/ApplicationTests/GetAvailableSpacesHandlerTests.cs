using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MockQueryable.Moq;
using Moq;
using ParkingManagement.Application.Handlers;
using ParkingManagement.Application.Queries;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Infrastructure.Data;

namespace ParkingManagement.Tests.ApplicationTests;

public class GetAvailableSpacesHandlerTests
{
    private readonly Mock<ParkingDbContext> _mockContext;
    private readonly GetAvailableSpacesHandler _handler;

    public GetAvailableSpacesHandlerTests()
    {
        var options = new DbContextOptionsBuilder<ParkingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _mockContext = new Mock<ParkingDbContext>(options);
        _handler = new GetAvailableSpacesHandler(_mockContext.Object);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmpty_WhenTimeRangeIsInvalid()
    {
        // Arrange
        var query = new GetAvailableSpacesQuery { StartTime = DateTime.Now.AddHours(1), EndTime = DateTime.Now };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldReturnAllSpaces_WhenNoReservationsExist()
    {
        // Arrange
        var query = new GetAvailableSpacesQuery { StartTime = DateTime.Now, EndTime = DateTime.Now.AddHours(1) };
        var spaces = new List<ParkingSpace> 
        { 
            new ParkingSpace { Id = 1, Code = "A1" },
            new ParkingSpace { Id = 2, Code = "A2" }
        }.AsQueryable().BuildMockDbSet();

        _mockContext.Setup(c => c.ParkingSpaces).Returns(spaces.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(s => s.Code == "A1");
        result.Should().Contain(s => s.Code == "A2");
    }

    [Fact]
    public async Task Handle_ShouldExcludeOccupiedSpaces()
    {
        // Arrange
        var start = DateTime.Now;
        var end = start.AddHours(1);
        var query = new GetAvailableSpacesQuery { StartTime = start, EndTime = end };

        var spaces = new List<ParkingSpace> 
        { 
            new ParkingSpace 
            { 
                Id = 1, Code = "A1", 
                Reservations = new List<Reservation> 
                { 
                    new Reservation { StartTime = start.AddMinutes(10), EndTime = start.AddMinutes(50) } 
                } 
            },
            new ParkingSpace { Id = 2, Code = "A2", Reservations = new List<Reservation>() }
        }.AsQueryable().BuildMockDbSet();

        _mockContext.Setup(c => c.ParkingSpaces).Returns(spaces.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().HaveCount(1);
        result.First().Code.Should().Be("A2");
    }
}
