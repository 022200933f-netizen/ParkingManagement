namespace ParkingManagement.Domain.Services;

public interface IParkingDomainService
{
    /// <summary>
    /// Valida si un espacio está disponible en un rango de tiempo específico.
    /// </summary>
    Task<bool> IsSpaceAvailableAsync(int spaceId, DateTime startTime, DateTime endTime);
}
