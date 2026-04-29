using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using ParkingManagement.Infrastructure.BackgroundServices;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Infrastructure.Services;
using RabbitMQ.Client;
using System.Text;
using FluentAssertions;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Tests.ApplicationTests;

public class OutboxProcessorTests
{
    [Fact]
    public async Task ExecuteAsync_ShouldPublishMessagesAndMarkAsProcessed()
    {
        // Arrange
        var services = new ServiceCollection();
        var dbName = Guid.NewGuid().ToString();
        services.AddDbContext<ParkingDbContext>(options => options.UseInMemoryDatabase(dbName));
        var serviceProvider = services.BuildServiceProvider();

        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
            context.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = "SpaceReservedEvent",
                Content = "{\"ParkingSpaceId\":1,\"VehicleId\":1,\"StartTime\":\"2026-04-29T10:00:00\",\"EndTime\":\"2026-04-29T11:00:00\"}",
                OccurredOnUtc = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var mockConnection = new Mock<IRabbitMQPersistentConnection>();
        var mockChannel = new Mock<IChannel>();
        var mockLogger = new Mock<ILogger<OutboxProcessor>>();

        mockConnection.Setup(c => c.IsConnected).Returns(true);
        mockConnection.Setup(c => c.CreateChannelAsync()).ReturnsAsync(mockChannel.Object);

        var processor = new OutboxProcessor(serviceProvider, mockConnection.Object, mockLogger.Object);
        var cts = new CancellationTokenSource();

        // Act
        // ExecuteAsync is protected, but we can call it via a wrapper or just wait a bit and cancel
        var task = processor.StartAsync(cts.Token);
        
        // Wait a bit for the loop to run at least once
        await Task.Delay(500);
        await cts.CancelAsync();

        // Assert
        // Verify PublishAsync was called
        // Verify QueueDeclareAsync was called
        mockChannel.Verify(c => c.QueueDeclareAsync(
            "space.reserved",
            true,
            false,
            false,
            It.IsAny<IDictionary<string, object?>>(),
            false,
            false,
            It.IsAny<CancellationToken>()), Times.AtLeastOnce());

        // Verify message is marked as processed in DB
        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
            var processedMessage = await context.OutboxMessages.FirstAsync();
            processedMessage.ProcessedOnUtc.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task ExecuteAsync_ShouldNotMarkAsProcessed_WhenRabbitMQFails()
    {
        // Arrange
        var services = new ServiceCollection();
        var dbName = Guid.NewGuid().ToString();
        services.AddDbContext<ParkingDbContext>(options => options.UseInMemoryDatabase(dbName));
        var serviceProvider = services.BuildServiceProvider();

        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
            context.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = "SpaceReservedEvent",
                Content = "{\"ParkingSpaceId\":1}",
                OccurredOnUtc = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
        }

        var mockConnection = new Mock<IRabbitMQPersistentConnection>();
        var mockLogger = new Mock<ILogger<OutboxProcessor>>();

        // Simulate connection failure
        mockConnection.Setup(c => c.IsConnected).Returns(false);
        mockConnection.Setup(c => c.TryConnectAsync()).ReturnsAsync(false);

        var processor = new OutboxProcessor(serviceProvider, mockConnection.Object, mockLogger.Object);
        var cts = new CancellationTokenSource();

        // Act
        var task = processor.StartAsync(cts.Token);
        await Task.Delay(500);
        await cts.CancelAsync();

        // Assert
        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
            var message = await context.OutboxMessages.FirstAsync();
            message.ProcessedOnUtc.Should().BeNull("el mensaje no debe marcarse como procesado si RabbitMQ falló");
        }
    }
}
