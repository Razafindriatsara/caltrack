using CalTrack.Application.Abstractions;
using CalTrack.Domain.Devices;
using CalTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CalTrack.Infrastructure.Repositories;

/// <summary>Gerätearten mit EF Core.</summary>
internal sealed class DeviceTypeRepository(CalTrackDbContext db) : IDeviceTypeRepository
{
    // FindAsync sucht zuerst im Speicher von EF Core, dann in der Datenbank.
    public async Task<DeviceType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.DeviceTypes.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<DeviceType>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.DeviceTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default) =>
        db.DeviceTypes.AnyAsync(t => t.Name.ToLower() == name.ToLower(), cancellationToken);

    public void Add(DeviceType deviceType) => db.DeviceTypes.Add(deviceType);
}

/// <summary>Standorte mit EF Core.</summary>
internal sealed class LocationRepository(CalTrackDbContext db) : ILocationRepository
{
    public async Task<Location?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Locations.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<Location>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Locations.AsNoTracking()
            .OrderBy(l => l.Building)
            .ThenBy(l => l.Room)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(string building, string room, CancellationToken cancellationToken = default) =>
        db.Locations.AnyAsync(
            l => l.Building.ToLower() == building.ToLower() && l.Room.ToLower() == room.ToLower(),
            cancellationToken);

    public void Add(Location location) => db.Locations.Add(location);
}
