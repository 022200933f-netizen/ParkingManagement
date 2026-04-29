using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using ParkingManagement.Application.Events;
using ParkingManagement.Infrastructure.Services;

namespace ParkingManagement.Infrastructure.BackgroundServices;

public class ReservationConsumer : BackgroundService
{
    private readonly IRabbitMQPersistentConnection _persistentConnection;
    private readonly ILogger<ReservationConsumer> _logger;
    private IChannel? _channel;

    public ReservationConsumer(
        IRabbitMQPersistentConnection persistentConnection,
        ILogger<ReservationConsumer> logger)
    {
        _persistentConnection = persistentConnection;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ReservationConsumer iniciando...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_persistentConnection.IsConnected)
                {
                    await _persistentConnection.TryConnectAsync();
                }

                if (_persistentConnection.IsConnected && _channel == null)
                {
                    _channel = await _persistentConnection.CreateChannelAsync();

                    await _channel.QueueDeclareAsync(
                        queue: "space.reserved", 
                        durable: true, 
                        exclusive: false, 
                        autoDelete: false, 
                        arguments: null, 
                        cancellationToken: stoppingToken);

                    var consumer = new AsyncEventingBasicConsumer(_channel);
                    consumer.ReceivedAsync += async (model, ea) =>
                    {
                        var body = ea.Body.ToArray();
                        var message = Encoding.UTF8.GetString(body);
                        
                        try 
                        {
                            var @event = JsonSerializer.Deserialize<SpaceReservedEvent>(message);

                            if (@event != null)
                            {
                                _logger.LogInformation("Evento recibido en consumidor: Espacio {SpaceId}", @event.ParkingSpaceId);
                            }

                            await _channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error procesando mensaje en consumidor.");
                            await _channel.BasicNackAsync(ea.DeliveryTag, false, false, stoppingToken);
                        }
                    };

                    await _channel.BasicConsumeAsync(
                        queue: "space.reserved", 
                        autoAck: false, 
                        consumer: consumer, 
                        cancellationToken: stoppingToken);
                    
                    _logger.LogInformation("Subscripción a RabbitMQ establecida.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el bucle del consumidor de RabbitMQ. Reintentando...");
                _channel = null; // Forzar recreación del canal
            }

            await Task.Delay(10000, stoppingToken); // Reintentar conexión cada 10 segundos si falla
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel != null) await _channel.CloseAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
