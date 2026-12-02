using CalTrack.Domain.Devices;

namespace CalTrack.Application.Abstractions;

/// <summary>
/// Speichern und Laden von Gerätearten.
/// </summary>
public interface IDeviceTypeRepository
{
    Task<DeviceType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Alle Gerätearten, sortiert nach Name.</summary>
    Task<IReadOnlyList<DeviceType>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Gibt es den Namen schon? Groß- und Kleinschreibung zählt dabei nicht.</summary>
    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken = default);

    void Add(DeviceType deviceType);
}

/// <summary>
/// Speichern und Laden von Standorten.
/// </summary>
public interface ILocationRepository
{
    Task<Location?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Alle Standorte, sortiert nach Gebäude und Raum.</summary>
    Task<IReadOnlyList<Location>> ListAsync(CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string building, string room, CancellationToken cancellationToken = default);

    void Add(Location location);
}

/// <summary>
/// "Arbeitseinheit": speichert alle vorgemerkten Änderungen auf einmal.
///
/// Beispiel: Ein Gerät bekommt eine Kalibrierung. Gerät und neuer Eintrag werden
/// zusammen gespeichert. Klappt etwas nicht, wird gar nichts gespeichert.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
