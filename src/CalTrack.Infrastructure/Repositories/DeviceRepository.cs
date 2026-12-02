using CalTrack.Application.Abstractions;
using CalTrack.Application.Common;
using CalTrack.Application.Devices;
using CalTrack.Domain.Devices;
using CalTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CalTrack.Infrastructure.Repositories;

/// <summary>
/// Echte Umsetzung von IDeviceRepository mit EF Core und PostgreSQL.
/// </summary>
internal sealed class DeviceRepository(CalTrackDbContext db) : IDeviceRepository
{
    public Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Devices
            // Include lädt verbundene Daten gleich mit (ein JOIN in SQL).
            // Ohne Include wären DeviceType und die Listen leer.
            .Include(d => d.DeviceType)
            .Include(d => d.Calibrations)
            .Include(d => d.Loans)
            // AsSplitQuery: drei kleine Abfragen statt einer riesigen.
            // Verhindert, dass Zeilen vervielfacht werden (Kalibrierungen × Ausleihen).
            .AsSplitQuery()
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<bool> InventoryNumberExistsAsync(string inventoryNumber, CancellationToken cancellationToken = default) =>
        db.Devices.AnyAsync(d => d.InventoryNumber == inventoryNumber, cancellationToken);

    public async Task<PagedResult<DeviceListRow>> SearchAsync(
        DeviceFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        // AsNoTracking: Wir lesen nur. EF Core muss sich die Objekte nicht für Änderungen merken.
        // Das ist schneller und spart Speicher.
        var query = db.Devices.AsNoTracking();

        // Filter nur anwenden, wenn ein Wert angegeben ist.
        if (filter.DeviceTypeId is { } typeId)
        {
            query = query.Where(d => d.DeviceTypeId == typeId);
        }

        if (filter.LocationId is { } locationId)
        {
            query = query.Where(d => d.LocationId == locationId);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(d => d.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // ILIKE ist PostgreSQL: Suche ohne Rücksicht auf Groß- und Kleinschreibung.
            // %text% heißt: "text" darf irgendwo vorkommen.
            var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.InventoryNumber, pattern) ||
                EF.Functions.ILike(d.Name, pattern) ||
                EF.Functions.ILike(d.SerialNumber, pattern));
        }

        // Gesamtzahl VOR dem Blättern zählen, sonst stimmt die Seitenanzahl nicht.
        var total = await query.CountAsync(cancellationToken);

        // Select baut direkt die Listenzeile. EF Core übersetzt das in SQL
        // und lädt nur die Spalten, die wir wirklich brauchen.
        // Join verbindet jedes Gerät mit seinem Standort, ähnlich wie JOIN in SQL.
        var rows = await query
            .Join(
                db.Locations,
                d => d.LocationId,
                l => l.Id,
                (d, l) => new { Device = d, Location = l })
            .OrderBy(x => x.Device.InventoryNumber)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(x => new DeviceListRow(
                x.Device.Id,
                x.Device.InventoryNumber,
                x.Device.Name,
                x.Device.Manufacturer,
                x.Device.DeviceType.Name,
                x.Location.Building + " / " + x.Location.Room,
                x.Device.Status,
                // Neueste Kalibrierung: nach Datum absteigend sortieren und die erste nehmen.
                x.Device.Calibrations
                    .OrderByDescending(c => c.CalibratedOn)
                    .Select(c => (DateOnly?)c.NextDueOn)
                    .FirstOrDefault(),
                x.Device.Calibrations
                    .OrderByDescending(c => c.CalibratedOn)
                    .Select(c => (Domain.Calibrations.CalibrationResult?)c.Result)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PagedResult<DeviceListRow>(rows, page.SafePage, page.SafePageSize, total);
    }

    public void Add(Device device) => db.Devices.Add(device);
}
