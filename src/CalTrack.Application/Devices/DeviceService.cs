using CalTrack.Application.Abstractions;
using CalTrack.Application.Common;
using CalTrack.Application.Loans;
using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Devices;

namespace CalTrack.Application.Devices;

/// <summary>
/// Anwendungsfälle rund um Geräte und ihre Kalibrierungen.
///
/// Jede Methode folgt demselben Ablauf:
/// 1. Daten laden (über die Repositories)
/// 2. Die Domain arbeiten lassen (dort stehen die Regeln)
/// 3. Speichern (über IUnitOfWork)
/// 4. Ein DTO zurückgeben
/// </summary>
public sealed class DeviceService(
    IDeviceRepository devices,
    IDeviceTypeRepository deviceTypes,
    ILocationRepository locations,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    // ---------------------------------------------------------------
    // Lesen
    // ---------------------------------------------------------------

    /// <summary>Geräteliste mit Filtern und Seiten.</summary>
    public async Task<PagedResult<DeviceListItem>> SearchAsync(
        DeviceFilter filter,
        PageRequest page,
        CancellationToken ct = default)
    {
        var rows = await devices.SearchAsync(filter, page, ct);
        var today = clock.Today();

        // Die Datenbank liefert nur Rohdaten. Ob die Kalibrierung HEUTE gültig ist,
        // berechnen wir hier. Dieselbe Regel wie in CalibrationRecord.IsValidOn.
        var items = rows.Items
            .Select(r => new DeviceListItem(
                r.Id,
                r.InventoryNumber,
                r.Name,
                r.Manufacturer,
                r.DeviceTypeName,
                r.Location,
                r.Status,
                r.NextCalibrationDueOn,
                CalibrationValid: r.LatestCalibrationResult == CalibrationResult.Passed
                                  && r.NextCalibrationDueOn >= today))
            .ToList();

        return new PagedResult<DeviceListItem>(items, rows.Page, rows.PageSize, rows.TotalCount);
    }

    /// <summary>Alle Details eines Geräts.</summary>
    public async Task<DeviceDetails> GetAsync(Guid id, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(id, ct);
        return ToDetails(device);
    }

    /// <summary>Kalibrierprotokoll, neueste zuerst.</summary>
    public async Task<IReadOnlyList<CalibrationDto>> GetCalibrationsAsync(Guid id, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(id, ct);
        return SortedCalibrations(device);
    }

    /// <summary>Darf das Gerät heute ausgeliehen werden?</summary>
    public async Task<AvailabilityDto> GetAvailabilityAsync(Guid id, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(id, ct);
        var (allowed, reason) = device.CanBeLoanedOn(clock.Today());
        return new AvailabilityDto(allowed, reason);
    }

    // ---------------------------------------------------------------
    // Schreiben
    // ---------------------------------------------------------------

    /// <summary>Legt ein neues Gerät an.</summary>
    public async Task<DeviceDetails> CreateAsync(CreateDeviceRequest request, CancellationToken ct = default)
    {
        // Geräteart und Standort müssen existieren.
        var deviceType = await deviceTypes.GetByIdAsync(request.DeviceTypeId, ct)
            ?? throw new NotFoundException("Geräteart", request.DeviceTypeId);
        var location = await locations.GetByIdAsync(request.LocationId, ct)
            ?? throw new NotFoundException("Standort", request.LocationId);

        // Der Konstruktor prüft die Pflichtfelder.
        var device = new Device(
            request.InventoryNumber,
            request.Name,
            request.Manufacturer,
            request.SerialNumber,
            deviceType,
            location);

        // Die Inventarnummer muss eindeutig sein.
        // Die Datenbank hat zusätzlich einen eindeutigen Index als letzte Sicherung.
        if (await devices.InventoryNumberExistsAsync(device.InventoryNumber, ct))
        {
            throw new ConflictException($"Die Inventarnummer {device.InventoryNumber} ist schon vergeben.");
        }

        devices.Add(device);
        await unitOfWork.SaveChangesAsync(ct);
        return ToDetails(device);
    }

    /// <summary>Bringt ein Gerät an einen anderen Standort.</summary>
    public async Task<DeviceDetails> MoveAsync(Guid id, MoveDeviceRequest request, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(id, ct);
        var location = await locations.GetByIdAsync(request.LocationId, ct)
            ?? throw new NotFoundException("Standort", request.LocationId);

        device.MoveTo(location);
        await unitOfWork.SaveChangesAsync(ct);
        return ToDetails(device);
    }

    /// <summary>Mustert ein Gerät aus.</summary>
    public async Task<DeviceDetails> RetireAsync(Guid id, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(id, ct);
        device.Retire();
        await unitOfWork.SaveChangesAsync(ct);
        return ToDetails(device);
    }

    /// <summary>Trägt eine Kalibrierung ein. Die Fälligkeit berechnet die Domain.</summary>
    public async Task<CalibrationDto> RecordCalibrationAsync(
        Guid id,
        RecordCalibrationRequest request,
        CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(id, ct);

        var record = device.RecordCalibration(
            request.CalibratedOn,
            request.Result,
            request.Inspector,
            clock.Today());

        await unitOfWork.SaveChangesAsync(ct);
        return CalibrationDto.From(record);
    }

    // ---------------------------------------------------------------
    // Hilfsmethoden
    // ---------------------------------------------------------------

    private async Task<Device> LoadDeviceAsync(Guid id, CancellationToken ct) =>
        await devices.GetByIdAsync(id, ct) ?? throw new NotFoundException("Gerät", id);

    private static List<CalibrationDto> SortedCalibrations(Device device) =>
        device.Calibrations
            .OrderByDescending(c => c.CalibratedOn)
            .Select(CalibrationDto.From)
            .ToList();

    private DeviceDetails ToDetails(Device device)
    {
        var today = clock.Today();
        var (allowed, reason) = device.CanBeLoanedOn(today);

        return new DeviceDetails(
            device.Id,
            device.InventoryNumber,
            device.Name,
            device.Manufacturer,
            device.SerialNumber,
            device.DeviceTypeId,
            device.DeviceType.Name,
            device.DeviceType.CalibrationIntervalMonths,
            device.LocationId,
            device.Status,
            device.NextCalibrationDueOn,
            new AvailabilityDto(allowed, reason),
            // Laufende Ausleihe, falls es eine gibt, sonst null.
            device.OpenLoan is { } loan ? LoanDto.From(loan, today) : null,
            SortedCalibrations(device));
    }
}
