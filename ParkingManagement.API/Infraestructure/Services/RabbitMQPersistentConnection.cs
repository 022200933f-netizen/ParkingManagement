using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.Extensions.Logging;
using System.Net.Sockets;

namespace ParkingManagement.Infrastructure.Services;

public class RabbitMQPersistentConnection : IRabbitMQPersistentConnection
{
    private readonly IConnectionFactory _connectionFactory;
    private readonly ILogger<RabbitMQPersistentConnection> _logger;
    private IConnection? _connection;
    private bool _disposed;
    private readonly object _lock = new();

    public RabbitMQPersistentConnection(
        IConnectionFactory connectionFactory, 
        ILogger<RabbitMQPersistentConnection> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public bool IsConnected => _connection is { IsOpen: true } && !_disposed;

    public async Task<IChannel> CreateChannelAsync()
    {
        if (!IsConnected)
        {
            await TryConnectAsync();
        }

        if (!IsConnected)
        {
            throw new InvalidOperationException("No hay conexiones de RabbitMQ disponibles.");
        }

        return await _connection!.CreateChannelAsync();
    }

    public async Task<bool> TryConnectAsync()
    {
        _logger.LogInformation("RabbitMQ Client intentando conectar...");

        lock (_lock)
        {
            if (IsConnected) return true;

            try
            {
                // En v7 el CreateConnectionAsync es la norma. 
                // Usamos GetAwaiter().GetResult() dentro de un lock es subóptimo pero común en Singleton connections.
                // Sin embargo, para evitar deadlocks en startup, lo envolvemos en un try catch robusto.
                _connection = _connectionFactory.CreateConnectionAsync().GetAwaiter().GetResult();
            }
            catch (SocketException ex)
            {
                _logger.LogWarning("No se pudo conectar a RabbitMQ (SocketException): {Message}", ex.Message);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("No se pudo conectar a RabbitMQ: {Message}", ex.Message);
                return false;
            }

            if (IsConnected)
            {
                _connection!.ConnectionShutdownAsync += OnConnectionShutdown;
                _connection!.CallbackExceptionAsync += OnCallbackException;
                _connection!.ConnectionBlockedAsync += OnConnectionBlocked;

                _logger.LogInformation("RabbitMQ Client adquirió una conexión persistente a {HostName}", _connection.Endpoint.HostName);

                return true;
            }

            return false;
        }
    }

    private Task OnConnectionBlocked(object sender, ConnectionBlockedEventArgs e)
    {
        if (_disposed) return Task.CompletedTask;
        _logger.LogWarning("Conexión de RabbitMQ bloqueada. Reintentando...");
        return TryConnectAsync();
    }

    private Task OnCallbackException(object sender, CallbackExceptionEventArgs e)
    {
        if (_disposed) return Task.CompletedTask;
        _logger.LogError(e.Exception, "Excepción en el callback de RabbitMQ. Reintentando...");
        return TryConnectAsync();
    }

    private Task OnConnectionShutdown(object sender, ShutdownEventArgs reason)
    {
        if (_disposed) return Task.CompletedTask;
        _logger.LogWarning("Conexión de RabbitMQ cerrada. Reintentando...");
        return TryConnectAsync();
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;

        try
        {
            _connection?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Error al cerrar la conexión de RabbitMQ.");
        }
    }
}
