using CalTrack.Application.Loans;
using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Devices;

namespace CalTrack.Application.Devices;

// Alle Datenpakete (DTOs) rund um Geräte an einer Stelle.

/// <summary>Anfrage: neues Gerät anlegen.</summary>
public sealed record CreateDeviceRequest(
    string InventoryNumber,
    string Name,
    string Manufacturer,
    string SerialNumber,
    Guid DeviceTypeId,
    Guid LocationId);

/// <summary>Anfrage: Gerät an einen anderen Standort bringen.</summary>
public sealed record MoveDeviceRequest(Guid LocationId);

/// <summary>Anfrage: Kalibrierung eintragen.</summary>
public sealed record RecordCalibrationRequest(DateOnly CalibratedOn, CalibrationResult Result, string Inspector);

/// <summary>
/// Filter für die Geräteliste. Jeder Filter ist optional (das "?" erlaubt null = nicht filtern).
/// </summary>
public sealed record DeviceFilter(
    Guid? DeviceTypeId = null,
    Guid? LocationId = null,
    DeviceStatus? Status = null,
    string? Search = null);

/// <summary>
/// Rohdaten einer Zeile, wie sie aus der Datenbank kommen.
/// Der Service ergänzt danach, was vom heutigen Datum abhängt.
/// </summary>
public sealed record DeviceListRow(
    Guid Id,
    string InventoryNumber,
    string Name,
    string Manufacturer,
    string DeviceTypeName,
    string Location,
    DeviceStatus Status,
    DateOnly? NextCalibrationDueOn,
    CalibrationResult? LatestCalibrationResult);

/// <summary>Antwort: eine Zeile in der Geräteliste.</summary>
public sealed record DeviceListItem(
    Guid Id,
    string InventoryNumber,
    string Name,
    string Manufacturer,
    string DeviceTypeName,
    string Location,
    DeviceStatus Status,
    DateOnly? NextCalibrationDueOn,
    bool CalibrationValid);

/// <summary>Antwort: ein Eintrag aus dem Kalibrierprotokoll.</summary>
public sealed record CalibrationDto(
    Guid Id,
    DateOnly CalibratedOn,
    CalibrationResult Result,
    string Inspector,
    DateOnly NextDueOn)
{
    public static CalibrationDto From(CalibrationRecord c) =>
        new(c.Id, c.CalibratedOn, c.Result, c.Inspector, c.NextDueOn);
}

/// <summary>
/// Antwort: Darf das Gerät heute ausgeliehen werden? Wenn nein, warum nicht?
/// </summary>
public sealed record AvailabilityDto(bool CanBeLoaned, string? Reason);

/// <summary>Antwort: alle Details zu einem Gerät.</summary>
public sealed record DeviceDetails(
    Guid Id,
    string InventoryNumber,
    string Name,
    string Manufacturer,
    string SerialNumber,
    Guid DeviceTypeId,
    string DeviceTypeName,
    int CalibrationIntervalMonths,
    Guid LocationId,
    DeviceStatus Status,
    DateOnly? NextCalibrationDueOn,
    AvailabilityDto Availability,
    LoanDto? OpenLoan,
    IReadOnlyList<CalibrationDto> Calibrations);
