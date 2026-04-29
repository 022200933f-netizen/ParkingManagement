using System;

namespace ParkingManagement.Application.Events;

public record SpaceReservedEvent(
    int ParkingSpaceId, 
    int VehicleId, 
    DateTime StartTime, 
    DateTime EndTime
);
