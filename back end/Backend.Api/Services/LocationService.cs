using Backend.Api.DTOs;
using Backend.Api.Repositories;

namespace Backend.Api.Services;

public class LocationService : ILocationService
{
    private readonly ILocationRepository _locationRepository;

    public LocationService(ILocationRepository locationRepository)
    {
        _locationRepository = locationRepository;
    }

    public async Task<IReadOnlyList<LocationDto>> GetAllLocationsAsync(CancellationToken cancellationToken = default)
    {
        var locations = await _locationRepository.GetAllAsync(cancellationToken);
        return locations.Select(x => new LocationDto(x.Id, x.Code, x.Name)).ToList();
    }
}