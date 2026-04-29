using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.Commands;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Services;
using ParkingManagement.Infrastructure.Data;
using System.Text.Json;
using MediatR;
using ParkingManagement.Application.Events;

namespace ParkingManagement.Application.Handlers;

public class CreateReservationHandler : IRequestHandler<CreateReservationCommand, bool>
{
    private readonly ParkingDbContext _context;
    private readonly IParkingDomainService _parkingService;

    public CreateReservationHandler(
        ParkingDbContext context, 
        IParkingDomainService parkingService)
    {
        _context = context;
        _parkingService = parkingService;
    }

    public async Task<bool> Handle(CreateReservationCommand command, CancellationToken cancellationToken)
    {
        if (command.StartTime >= command.EndTime)
            return false;

        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var space = await _context.GetSpaceForUpdateAsync(command.ParkingSpaceId, cancellationToken);

                if (space == null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return false;
                }

                bool isAvailable = await _parkingService.IsSpaceAvailableAsync(
                    command.ParkingSpaceId, command.StartTime, command.EndTime);

                if (!isAvailable)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return false;
                }

                var vehicle = await _context.Vehicles
                    .FirstOrDefaultAsync(v => v.Plate == command.VehiclePlate, cancellationToken);

                if (vehicle == null)
                {
                    vehicle = new Vehicle { Plate = command.VehiclePlate };
                    _context.Vehicles.Add(vehicle);
                    await _context.SaveChangesAsync(cancellationToken);
                }

                var reservation = new Reservation
                {
                    ParkingSpaceId = command.ParkingSpaceId,
                    VehicleId = vehicle.Id,
                    StartTime = command.StartTime,
                    EndTime = command.EndTime
                };

                _context.Reservations.Add(reservation);

                var @event = new SpaceReservedEvent(
                    reservation.ParkingSpaceId, 
                    reservation.VehicleId, 
                    reservation.StartTime, 
                    reservation.EndTime);

                var outboxMessage = new OutboxMessage
                {
                    Id = Guid.NewGuid(),
                    OccurredOnUtc = DateTime.UtcNow,
                    Type = typeof(SpaceReservedEvent).Name,
                    Content = JsonSerializer.Serialize(@event)
                };

                _context.OutboxMessages.Add(outboxMessage);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return true;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }
}
