using CalTrack.Application.Abstractions;
using CalTrack.Application.Common;
using CalTrack.Domain.Devices;

namespace CalTrack.Application.Locations;

/// <summary>Anfrage: neuen Standort anlegen.</summary>
public sealed record CreateLocationRequest(string Building, string Room);

/// <summary>Antwort: ein Standort.</summary>
public sealed record LocationDto(Guid Id, string Building, string Room)
{
    public static LocationDto From(Location l) => new(l.Id, l.Building, l.Room);
}

/// <summary>
/// Anwendungsfälle rund um Standorte.
/// </summary>
public sealed class LocationService(ILocationRepository locations, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<LocationDto>> ListAsync(CancellationToken ct = default)
    {
        var all = await locations.ListAsync(ct);
        return all.Select(LocationDto.From).ToList();
    }

    public async Task<LocationDto> CreateAsync(CreateLocationRequest request, CancellationToken ct = default)
    {
        var location = new Location(request.Building, request.Room);

        if (await locations.ExistsAsync(location.Building, location.Room, ct))
        {
            throw new ConflictException($"Den Standort {location} gibt es schon.");
        }

        locations.Add(location);
        await unitOfWork.SaveChangesAsync(ct);
        return LocationDto.From(location);
    }
}
