using CalTrack.Application.Common;
using CalTrack.Application.Devices;
using CalTrack.Application.DeviceTypes;
using CalTrack.Application.Loans;
using CalTrack.Application.Locations;
using CalTrack.Application.Security;
using CalTrack.Application.Users;
using FluentValidation;

namespace CalTrack.Application.Validation;

// Validatoren prüfen die EINGABE, bevor überhaupt etwas geladen wird:
// Pflichtfelder, Längen, Formate, Zahlenbereiche.
//
// Unterschied zur Domain:
// - Validator: "Ist die Anfrage vollständig und sinnvoll?" Meldet ALLE Fehler auf einmal.
// - Domain:    "Ist das fachlich erlaubt?" (z. B. Kalibrierung abgelaufen). Bricht beim ersten Fehler ab.
//
// Die Höchstlängen passen zu den Spalten in der Datenbank (siehe Infrastructure/Persistence/Configurations).
// Jeder Validator erbt von AbstractValidator<T>. Die Regeln stehen im Konstruktor.

/// <summary>Prüft eine neue Geräteart.</summary>
public sealed class CreateDeviceTypeRequestValidator : AbstractValidator<CreateDeviceTypeRequest>
{
    public CreateDeviceTypeRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Der Name ist Pflicht.")
            .MaximumLength(100).WithMessage("Der Name darf höchstens 100 Zeichen haben.");

        RuleFor(x => x.CalibrationIntervalMonths)
            .InclusiveBetween(1, 120).WithMessage("Das Kalibrierintervall muss zwischen 1 und 120 Monaten liegen.");
    }
}

/// <summary>Prüft ein neues Kalibrierintervall.</summary>
public sealed class ChangeIntervalRequestValidator : AbstractValidator<ChangeIntervalRequest>
{
    public ChangeIntervalRequestValidator()
    {
        RuleFor(x => x.CalibrationIntervalMonths)
            .InclusiveBetween(1, 120).WithMessage("Das Kalibrierintervall muss zwischen 1 und 120 Monaten liegen.");
    }
}

/// <summary>Prüft einen neuen Standort.</summary>
public sealed class CreateLocationRequestValidator : AbstractValidator<CreateLocationRequest>
{
    public CreateLocationRequestValidator()
    {
        RuleFor(x => x.Building)
            .NotEmpty().WithMessage("Das Gebäude ist Pflicht.")
            .MaximumLength(50).WithMessage("Das Gebäude darf höchstens 50 Zeichen haben.");

        RuleFor(x => x.Room)
            .NotEmpty().WithMessage("Der Raum ist Pflicht.")
            .MaximumLength(50).WithMessage("Der Raum darf höchstens 50 Zeichen haben.");
    }
}

/// <summary>Prüft ein neues Gerät.</summary>
public sealed class CreateDeviceRequestValidator : AbstractValidator<CreateDeviceRequest>
{
    public CreateDeviceRequestValidator()
    {
        // Inventarnummer: nur Großbuchstaben, Ziffern und Bindestriche, zum Beispiel INV-0042.
        RuleFor(x => x.InventoryNumber)
            .NotEmpty().WithMessage("Die Inventarnummer ist Pflicht.")
            .MaximumLength(50).WithMessage("Die Inventarnummer darf höchstens 50 Zeichen haben.")
            .Matches("^[A-Z0-9-]+$").WithMessage("Die Inventarnummer darf nur Großbuchstaben, Ziffern und Bindestriche enthalten.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Die Bezeichnung ist Pflicht.")
            .MaximumLength(200).WithMessage("Die Bezeichnung darf höchstens 200 Zeichen haben.");

        RuleFor(x => x.Manufacturer)
            .NotEmpty().WithMessage("Der Hersteller ist Pflicht.")
            .MaximumLength(100).WithMessage("Der Hersteller darf höchstens 100 Zeichen haben.");

        RuleFor(x => x.SerialNumber)
            .NotEmpty().WithMessage("Die Seriennummer ist Pflicht.")
            .MaximumLength(100).WithMessage("Die Seriennummer darf höchstens 100 Zeichen haben.");

        // NotEmpty bei einer Guid heißt: nicht 00000000-0000-0000-0000-000000000000.
        RuleFor(x => x.DeviceTypeId).NotEmpty().WithMessage("Die Geräteart ist Pflicht.");
        RuleFor(x => x.LocationId).NotEmpty().WithMessage("Der Standort ist Pflicht.");
    }
}

/// <summary>Prüft einen Standortwechsel.</summary>
public sealed class MoveDeviceRequestValidator : AbstractValidator<MoveDeviceRequest>
{
    public MoveDeviceRequestValidator()
    {
        RuleFor(x => x.LocationId).NotEmpty().WithMessage("Der Standort ist Pflicht.");
    }
}

/// <summary>Prüft eine neue Kalibrierung.</summary>
public sealed class RecordCalibrationRequestValidator : AbstractValidator<RecordCalibrationRequest>
{
    public RecordCalibrationRequestValidator()
    {
        // default(DateOnly) ist der 01.01.0001. Das passiert, wenn das Feld im JSON fehlt.
        RuleFor(x => x.CalibratedOn).NotEmpty().WithMessage("Das Kalibrierdatum ist Pflicht.");

        RuleFor(x => x.Result).IsInEnum().WithMessage("Das Ergebnis muss Passed oder Failed sein.");

        RuleFor(x => x.Inspector)
            .NotEmpty().WithMessage("Der Prüfer ist Pflicht.")
            .MaximumLength(100).WithMessage("Der Prüfer darf höchstens 100 Zeichen haben.");
    }
}

/// <summary>Prüft eine Ausleihe. Braucht das heutige Datum, darum bekommt er den TimeProvider.</summary>
public sealed class LendDeviceRequestValidator : AbstractValidator<LendDeviceRequest>
{
    /// <summary>Längste erlaubte Ausleihe in Tagen.</summary>
    public const int MaxLoanDays = 90;

    public LendDeviceRequestValidator(TimeProvider clock)
    {
        RuleFor(x => x.PlannedReturnOn)
            .NotEmpty().WithMessage("Das geplante Rückgabedatum ist Pflicht.")
            // Must: eigene Regel als Funktion. "date" ist der Wert des Feldes.
            .Must(date => date >= clock.Today())
                .WithMessage("Das Rückgabedatum darf nicht in der Vergangenheit liegen.")
            .Must(date => date <= clock.Today().AddDays(MaxLoanDays))
                .WithMessage($"Eine Ausleihe darf höchstens {MaxLoanDays} Tage dauern.");
    }
}

/// <summary>Prüft eine Rollenänderung.</summary>
public sealed class ChangeRoleRequestValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleRequestValidator()
    {
        RuleFor(x => x.Role)
            .Must(role => Roles.All.Contains(role))
            .WithMessage($"Die Rolle muss eine von diesen sein: {string.Join(", ", Roles.All)}.");
    }
}
