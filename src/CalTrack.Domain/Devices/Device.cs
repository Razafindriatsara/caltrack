using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Common;
using CalTrack.Domain.Loans;

namespace CalTrack.Domain.Devices;

/// <summary>
/// Ein Messgerät. Das ist die wichtigste Klasse im Projekt.
///
/// Alle Regeln rund um das Gerät stehen hier an einer Stelle:
/// - Ein Gerät kann kalibriert werden.
/// - Ein Gerät darf nur ausgeliehen werden, wenn es frei ist und eine gültige Kalibrierung hat.
/// - Ein ausgemustertes Gerät darf nichts mehr.
///
/// Die Eigenschaften haben "private set". Man kann sie von außen lesen, aber nicht direkt ändern.
/// Ändern geht nur über die Methoden. So wird jede Änderung geprüft.
/// </summary>
public sealed class Device : Entity
{
    // Private Listen. Von außen sieht man sie nur als schreibgeschützte Liste (siehe unten).
    private readonly List<CalibrationRecord> _calibrations = new();
    private readonly List<Loan> _loans = new();

    /// <summary>Interne Inventarnummer, zum Beispiel "INV-2027-0042".</summary>
    public string InventoryNumber { get; private set; } = string.Empty;

    /// <summary>Bezeichnung, zum Beispiel "Oszilloskop RTB2004".</summary>
    public string Name { get; private set; } = string.Empty;

    public string Manufacturer { get; private set; } = string.Empty;

    public string SerialNumber { get; private set; } = string.Empty;

    public Guid DeviceTypeId { get; private set; }

    /// <summary>
    /// Die Geräteart. Wir brauchen sie für das Kalibrierintervall.
    /// "= null!" sagt dem Compiler: EF Core füllt das beim Laden, keine Sorge.
    /// </summary>
    public DeviceType DeviceType { get; private set; } = null!;

    public Guid LocationId { get; private set; }

    public DeviceStatus Status { get; private set; } = DeviceStatus.Available;

    /// <summary>Alle Kalibrierungen dieses Geräts, nur zum Lesen.</summary>
    public IReadOnlyList<CalibrationRecord> Calibrations => _calibrations;

    /// <summary>Alle Ausleihen dieses Geräts, nur zum Lesen.</summary>
    public IReadOnlyList<Loan> Loans => _loans;

    // Nur für EF Core.
    private Device()
    {
    }

    public Device(
        string inventoryNumber,
        string name,
        string manufacturer,
        string serialNumber,
        DeviceType deviceType,
        Location location)
    {
        InventoryNumber = Guard.NotEmpty(inventoryNumber, "Inventarnummer");
        Name = Guard.NotEmpty(name, "Bezeichnung");
        Manufacturer = Guard.NotEmpty(manufacturer, "Hersteller");
        SerialNumber = Guard.NotEmpty(serialNumber, "Seriennummer");

        // "?? throw" heißt: Wenn der Wert null ist, sofort einen Fehler werfen.
        DeviceType = deviceType ?? throw new DomainException("Eine Geräteart ist Pflicht.");
        DeviceTypeId = deviceType.Id;

        if (location is null)
        {
            throw new DomainException("Ein Standort ist Pflicht.");
        }

        LocationId = location.Id;
    }

    // ---------------------------------------------------------------
    // Kalibrierung
    // ---------------------------------------------------------------

    /// <summary>
    /// Die neueste Kalibrierung, oder null, wenn das Gerät noch nie kalibriert wurde.
    /// "Neueste" heißt: das späteste Kalibrierdatum.
    /// </summary>
    public CalibrationRecord? LatestCalibration =>
        _calibrations.MaxBy(c => c.CalibratedOn);

    /// <summary>
    /// Bis wann ist das Gerät kalibriert? Null, wenn es noch keine Kalibrierung gibt.
    /// </summary>
    public DateOnly? NextCalibrationDueOn => LatestCalibration?.NextDueOn;

    /// <summary>
    /// Trägt eine neue Kalibrierung ein.
    /// Die nächste Fälligkeit wird automatisch aus dem Intervall der Geräteart berechnet.
    /// </summary>
    /// <param name="calibratedOn">Tag der Kalibrierung.</param>
    /// <param name="result">Bestanden oder nicht bestanden.</param>
    /// <param name="inspector">Wer kalibriert hat.</param>
    /// <param name="today">Heutiges Datum. Wird übergeben, damit Tests ein festes Datum nutzen können.</param>
    public CalibrationRecord RecordCalibration(
        DateOnly calibratedOn,
        CalibrationResult result,
        string inspector,
        DateOnly today)
    {
        EnsureNotRetired();

        // Eine Kalibrierung in der Zukunft ergibt keinen Sinn.
        if (calibratedOn > today)
        {
            throw new DomainException("Das Kalibrierdatum darf nicht in der Zukunft liegen.");
        }

        var record = new CalibrationRecord(
            Id,
            calibratedOn,
            result,
            inspector,
            DeviceType.CalibrationIntervalMonths);

        _calibrations.Add(record);
        return record;
    }

    /// <summary>
    /// Hat das Gerät am angegebenen Tag eine gültige Kalibrierung?
    /// Es zählt nur die neueste Kalibrierung.
    /// </summary>
    public bool HasValidCalibrationOn(DateOnly day) =>
        LatestCalibration?.IsValidOn(day) ?? false;

    /// <summary>
    /// Wird die Kalibrierung in den nächsten Tagen fällig?
    /// Das braucht später das Dashboard und der tägliche Erinnerungsjob.
    /// </summary>
    /// <param name="day">Heutiges Datum.</param>
    /// <param name="warningDays">Wie viele Tage vorher gewarnt wird, zum Beispiel 30.</param>
    public bool IsCalibrationDueSoon(DateOnly day, int warningDays)
    {
        if (NextCalibrationDueOn is not { } dueOn)
        {
            // Noch nie kalibriert: Das ist nicht "bald fällig", sondern schon ein Problem.
            // Darum kümmert sich HasValidCalibrationOn.
            return false;
        }

        return day <= dueOn && dueOn <= day.AddDays(warningDays);
    }

    // ---------------------------------------------------------------
    // Ausleihe
    // ---------------------------------------------------------------

    /// <summary>
    /// Die gerade laufende Ausleihe, oder null, wenn das Gerät frei ist.
    /// </summary>
    public Loan? OpenLoan => _loans.SingleOrDefault(l => l.IsOpen);

    /// <summary>
    /// Prüft, ob das Gerät heute ausgeliehen werden darf.
    /// Gibt zusätzlich einen Grund zurück, damit die Oberfläche ihn anzeigen kann.
    /// </summary>
    /// <returns>(true, null) wenn erlaubt, sonst (false, Grund).</returns>
    public (bool Allowed, string? Reason) CanBeLoanedOn(DateOnly day)
    {
        // Die Regeln werden der Reihe nach geprüft. Die erste, die nicht passt, gewinnt.
        if (Status == DeviceStatus.Retired)
        {
            return (false, "Das Gerät ist ausgemustert.");
        }

        if (Status == DeviceStatus.OnLoan)
        {
            return (false, "Das Gerät ist schon ausgeliehen.");
        }

        if (LatestCalibration is null)
        {
            return (false, "Das Gerät wurde noch nie kalibriert.");
        }

        if (LatestCalibration.Result == CalibrationResult.Failed)
        {
            return (false, "Die letzte Kalibrierung ist nicht bestanden.");
        }

        if (!HasValidCalibrationOn(day))
        {
            return (false, "Die Kalibrierung ist abgelaufen.");
        }

        return (true, null);
    }

    /// <summary>
    /// Leiht das Gerät aus. Wirft einen Fehler, wenn eine Regel das verbietet.
    /// </summary>
    public Loan Lend(string userId, DateOnly today, DateOnly plannedReturnOn)
    {
        var (allowed, reason) = CanBeLoanedOn(today);
        if (!allowed)
        {
            throw new DomainException(reason!);
        }

        // Zusätzliche Regel: Das Gerät muss bis zur geplanten Rückgabe kalibriert bleiben.
        // Sonst wäre es während der Ausleihe ungültig.
        if (!HasValidCalibrationOn(plannedReturnOn))
        {
            throw new DomainException(
                $"Die Kalibrierung läuft am {NextCalibrationDueOn:dd.MM.yyyy} ab, also vor der geplanten Rückgabe.");
        }

        var loan = new Loan(Id, userId, today, plannedReturnOn);
        _loans.Add(loan);
        Status = DeviceStatus.OnLoan;
        return loan;
    }

    /// <summary>
    /// Nimmt das Gerät zurück. Danach ist es wieder frei.
    /// </summary>
    public void Return(DateOnly today)
    {
        var loan = OpenLoan ?? throw new DomainException("Das Gerät ist gerade nicht ausgeliehen.");
        loan.Close(today);
        Status = DeviceStatus.Available;
    }

    // ---------------------------------------------------------------
    // Sonstiges
    // ---------------------------------------------------------------

    /// <summary>
    /// Ändert den Standort, zum Beispiel nach einem Umzug ins andere Labor.
    /// </summary>
    public void MoveTo(Location location)
    {
        EnsureNotRetired();
        LocationId = (location ?? throw new DomainException("Ein Standort ist Pflicht.")).Id;
    }

    /// <summary>
    /// Mustert das Gerät aus. Ein ausgeliehenes Gerät muss erst zurückkommen.
    /// </summary>
    public void Retire()
    {
        if (Status == DeviceStatus.OnLoan)
        {
            throw new DomainException("Ein ausgeliehenes Gerät kann nicht ausgemustert werden.");
        }

        Status = DeviceStatus.Retired;
    }

    // Kleine Hilfsmethode, damit die gleiche Prüfung nicht dreimal dasteht.
    private void EnsureNotRetired()
    {
        if (Status == DeviceStatus.Retired)
        {
            throw new DomainException("Das Gerät ist ausgemustert und kann nicht mehr geändert werden.");
        }
    }
}
