using CalTrack.Application.Common;
using CalTrack.Application.Devices;
using CalTrack.Domain.Devices;

namespace CalTrack.Application.Abstractions;

/// <summary>
/// Vertrag (Schnittstelle) für das Speichern und Laden von Geräten.
///
/// Warum eine Schnittstelle?
/// Die Anwendungsschicht soll nicht wissen, WIE gespeichert wird (PostgreSQL, Datei, Speicher).
/// Sie kennt nur diese Methoden. Die echte Umsetzung mit EF Core steht in
/// CalTrack.Infrastructure/Repositories/DeviceRepository.cs.
/// Vorteil: In Tests kann man eine einfache Fake-Version verwenden.
/// </summary>
public interface IDeviceRepository
{
    /// <summary>Lädt ein Gerät mit Geräteart, Kalibrierungen und Ausleihen, oder null.</summary>
    Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gibt es schon ein Gerät mit dieser Inventarnummer?</summary>
    Task<bool> InventoryNumberExistsAsync(string inventoryNumber, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sucht Geräte mit Filtern und liefert eine Seite der Ergebnisse.
    /// Gibt fertige Listeneinträge zurück, damit die Datenbank nur die nötigen Spalten lädt.
    /// </summary>
    Task<PagedResult<DeviceListRow>> SearchAsync(
        DeviceFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>Merkt ein neues Gerät zum Speichern vor. Gespeichert wird erst mit IUnitOfWork.</summary>
    void Add(Device device);
}
