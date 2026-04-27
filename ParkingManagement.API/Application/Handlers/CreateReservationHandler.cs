using ParkingManagement.Application.Commands;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Events;
using ParkingManagement.Infrastructure.Data;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace ParkingManagement.Application.Handlers;

public class CreateReservationHandler
{
    private readonly ParkingDbContext _context;
    private readonly IConnectionFactory _connectionFactory;

    public CreateReservationHandler(ParkingDbContext context, IConnectionFactory connectionFactory)
    {
        _context = context;
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> Handle(CreateReservationCommand command)
    {
        var space = await _context.ParkingSpaces.FindAsync(command.ParkingSpaceId);

        if (space == null)
            return false;

        if (space.IsOccupied && space.OccupiedUntil > command.StartTime)
            return false;

        // Realizar reserva
        space.IsOccupied = true;
        space.OccupiedUntil = command.EndTime;

        await _context.SaveChangesAsync();

        // Publicar evento
        var @event = new SpaceReservedEvent
        {
            ParkingSpaceId = command.ParkingSpaceId,
            VehiclePlate = command.VehiclePlate,
            StartTime = command.StartTime,
            EndTime = command.EndTime
        };

        await PublishEventAsync(@event);

        Console.WriteLine($"[Éxito] Reserva creada para espacio {command.ParkingSpaceId}");
        return true;
    }

    private async Task PublishEventAsync(SpaceReservedEvent @event)
    {
        // Crear conexión y canal de forma asíncrona (estilo RabbitMQ.Client v7)
        using var connection = await _connectionFactory.CreateConnectionAsync();
        using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(queue: "parking.reserved",
                                       durable: true,
                                       exclusive: false,
                                       autoDelete: false,
                                       arguments: null);

        var message = JsonSerializer.Serialize(@event);
        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(exchange: "",
                                       routingKey: "parking.reserved",
                                       mandatory: false,
                                       body: body);

        Console.WriteLine($"[x] Evento publicado: Reserva en espacio {@event.ParkingSpaceId}");
    }
}