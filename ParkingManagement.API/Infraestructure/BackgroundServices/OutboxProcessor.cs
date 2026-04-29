using Microsoft.EntityFrameworkCore;
using ParkingManagement.Infrastructure.Data;
using ParkingManagement.Infrastructure.Services;
using RabbitMQ.Client;
using System.Text;

namespace ParkingManagement.Infrastructure.BackgroundServices;

public class OutboxProcessor : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IRabbitMQPersistentConnection _persistentConnection;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(
        IServiceProvider serviceProvider, 
        IRabbitMQPersistentConnection persistentConnection,
        ILogger<OutboxProcessor> logger)
    {
        _serviceProvider = serviceProvider;
        _persistentConnection = persistentConnection;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessor iniciando...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();

                // Si la DB no está lista, esto fallará y el catch lo manejará
                var messages = await context.OutboxMessages
                    .Where(m => m.ProcessedOnUtc == null)
                    .OrderBy(m => m.OccurredOnUtc)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                if (messages.Any())
                {
                    if (!_persistentConnection.IsConnected)
                    {
                        await _persistentConnection.TryConnectAsync();
                    }

                    if (_persistentConnection.IsConnected)
                    {
                        using var channel = await _persistentConnection.CreateChannelAsync();
                        
                        await channel.QueueDeclareAsync(
                            queue: "space.reserved", 
                            durable: true, 
                            exclusive: false, 
                            autoDelete: false);

                        foreach (var message in messages)
                        {
                            try
                            {
                                var body = Encoding.UTF8.GetBytes(message.Content);
                                
                                await channel.BasicPublishAsync(
                                    exchange: string.Empty,
                                    routingKey: "space.reserved",
                                    body: body);

                                message.ProcessedOnUtc = DateTime.UtcNow;
                                _logger.LogInformation("Evento {Type} publicado desde el Outbox.", message.Type);
                            }
                            catch (Exception ex)
                            {
                                message.Error = ex.Message;
                                _logger.LogError(ex, "Error al publicar mensaje individual de Outbox.");
                            }
                        }

                        await context.SaveChangesAsync(stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico en OutboxProcessor. Reintentando en el siguiente ciclo.");
            }

            await Task.Delay(5000, stoppingToken);
        }
    }
}
