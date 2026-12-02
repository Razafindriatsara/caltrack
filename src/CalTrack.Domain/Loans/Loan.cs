using CalTrack.Domain.Common;

namespace CalTrack.Domain.Loans;

/// <summary>
/// Eine Ausleihe: Wer hat welches Gerät von wann bis wann?
/// </summary>
public sealed class Loan : Entity
{
    public Guid DeviceId { get; private set; }

    /// <summary>
    /// Kennung der Person, die ausleiht.
    /// Das ist ein Text, weil die Benutzer später von ASP.NET Core Identity kommen.
    /// Identity verwendet Texte als Benutzer-Id.
    /// </summary>
    public string UserId { get; private set; } = string.Empty;

    /// <summary>An welchem Tag wurde das Gerät abgeholt?</summary>
    public DateOnly LoanedOn { get; private set; }

    /// <summary>Bis wann soll das Gerät zurückkommen?</summary>
    public DateOnly PlannedReturnOn { get; private set; }

    /// <summary>
    /// Wann kam das Gerät wirklich zurück?
    /// Das Fragezeichen bedeutet: Der Wert darf fehlen (null). Solange er fehlt, läuft die Ausleihe noch.
    /// </summary>
    public DateOnly? ReturnedOn { get; private set; }

    /// <summary>Läuft die Ausleihe noch?</summary>
    public bool IsOpen => ReturnedOn is null;

    // Nur für EF Core.
    private Loan()
    {
    }

    // Nur das Gerät selbst legt eine Ausleihe an (siehe Device.Lend).
    internal Loan(Guid deviceId, string userId, DateOnly loanedOn, DateOnly plannedReturnOn)
    {
        if (plannedReturnOn < loanedOn)
        {
            throw new DomainException("Das Rückgabedatum darf nicht vor dem Ausleihdatum liegen.");
        }

        DeviceId = deviceId;
        UserId = Guard.NotEmpty(userId, "Benutzer");
        LoanedOn = loanedOn;
        PlannedReturnOn = plannedReturnOn;
    }

    /// <summary>
    /// Ist die Ausleihe überfällig? Also noch offen und das geplante Datum ist vorbei?
    /// </summary>
    public bool IsOverdueOn(DateOnly day) => IsOpen && day > PlannedReturnOn;

    // Schließt die Ausleihe. Wird nur von Device.Return aufgerufen.
    internal void Close(DateOnly returnedOn)
    {
        if (!IsOpen)
        {
            throw new DomainException("Diese Ausleihe ist schon abgeschlossen.");
        }

        if (returnedOn < LoanedOn)
        {
            throw new DomainException("Die Rückgabe kann nicht vor der Ausleihe liegen.");
        }

        ReturnedOn = returnedOn;
    }
}
