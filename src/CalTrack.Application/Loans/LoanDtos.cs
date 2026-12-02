using CalTrack.Domain.Loans;

namespace CalTrack.Application.Loans;

/// <summary>Anfrage: Gerät ausleihen. Ausleihdatum ist immer heute.</summary>
public sealed record LendDeviceRequest(DateOnly PlannedReturnOn);

/// <summary>Antwort: eine Ausleihe.</summary>
public sealed record LoanDto(
    Guid Id,
    Guid DeviceId,
    string UserId,
    DateOnly LoanedOn,
    DateOnly PlannedReturnOn,
    DateOnly? ReturnedOn,
    bool IsOverdue)
{
    // "today" wird gebraucht, um "überfällig" zu berechnen.
    public static LoanDto From(Loan loan, DateOnly today) =>
        new(loan.Id, loan.DeviceId, loan.UserId, loan.LoanedOn, loan.PlannedReturnOn, loan.ReturnedOn, loan.IsOverdueOn(today));
}

/// <summary>
/// Filter für die Ausleihliste.
/// </summary>
/// <param name="OpenOnly">Nur laufende Ausleihen.</param>
/// <param name="OverdueOnly">Nur überfällige Ausleihen.</param>
/// <param name="UserId">Nur Ausleihen dieser Person. Null = alle.</param>
public sealed record LoanFilter(bool OpenOnly = false, bool OverdueOnly = false, string? UserId = null);

/// <summary>Antwort: eine Zeile in der Ausleihliste, mit Gerät und Person.</summary>
public sealed record LoanListItem(
    Guid Id,
    Guid DeviceId,
    string InventoryNumber,
    string DeviceName,
    string UserId,
    string? UserEmail,
    DateOnly LoanedOn,
    DateOnly PlannedReturnOn,
    DateOnly? ReturnedOn,
    bool IsOverdue);
