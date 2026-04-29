using RabbitMQ.Client;

namespace ParkingManagement.Infrastructure.Services;

public interface IRabbitMQPersistentConnection : IDisposable
{
    bool IsConnected { get; }
    Task<bool> TryConnectAsync();
    Task<IChannel> CreateChannelAsync();
}
