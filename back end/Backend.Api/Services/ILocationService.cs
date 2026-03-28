using Backend.Api.DTOs;

namespace Backend.Api.Services;

public interface ILocationService
{
    Task<IReadOnlyList<LocationDto>> GetAllLocationsAsync(CancellationToken cancellationToken = default);
}