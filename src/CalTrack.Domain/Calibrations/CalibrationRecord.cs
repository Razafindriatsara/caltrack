using CalTrack.Domain.Common;

namespace CalTrack.Domain.Calibrations;

/// <summary>
/// Ein Eintrag im Kalibrierprotokoll eines Geräts.
/// Jede Kalibrierung wird gespeichert. So sieht man später die ganze Geschichte des Geräts.
/// </summary>
public sealed class CalibrationRecord : Entity
{
    /// <summary>Zu welchem Gerät gehört dieser Eintrag?</summary>
    public Guid DeviceId { get; private set; }

    /// <summary>An welchem Tag wurde kalibriert?</summary>
    public DateOnly CalibratedOn { get; private set; }

    /// <summary>Bestanden oder nicht bestanden.</summary>
    public CalibrationResult Result { get; private set; }

    /// <summary>Wer hat kalibriert? Name der Person oder des Prüflabors.</summary>
    public string Inspector { get; private set; } = string.Empty;

    /// <summary>
    /// Bis wann gilt diese Kalibrierung?
    /// Wird beim Anlegen einmal berechnet und dann gespeichert.
    /// So bleibt der alte Wert richtig, auch wenn sich das Intervall der Geräteart später ändert.
    /// </summary>
    public DateOnly NextDueOn { get; private set; }

    // Nur für EF Core.
    private CalibrationRecord()
    {
    }

    // "internal": Nur Klassen im Domain-Projekt dürfen einen Eintrag anlegen.
    // Von außen geht das nur über Device.RecordCalibration(...).
    // So kann niemand einen Eintrag am Gerät vorbei erzeugen.
    internal CalibrationRecord(
        Guid deviceId,
        DateOnly calibratedOn,
        CalibrationResult result,
        string inspector,
        int intervalMonths)
    {
        DeviceId = deviceId;
        CalibratedOn = calibratedOn;
        Result = result;
        Inspector = Guard.NotEmpty(inspector, "Prüfer");

        // Nächste Fälligkeit = Kalibrierdatum plus Intervall in Monaten.
        // Beispiel: 15.01.2027 plus 12 Monate = 15.01.2028.
        NextDueOn = calibratedOn.AddMonths(Guard.Positive(intervalMonths, "Kalibrierintervall"));
    }

    /// <summary>
    /// Ist diese Kalibrierung am angegebenen Tag noch gültig?
    /// Gültig heißt: bestanden UND das Fälligkeitsdatum ist noch nicht vorbei.
    /// Am Fälligkeitstag selbst gilt sie noch.
    /// </summary>
    public bool IsValidOn(DateOnly day) =>
        Result == CalibrationResult.Passed && day <= NextDueOn;
}
