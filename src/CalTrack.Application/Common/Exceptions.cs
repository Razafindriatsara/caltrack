namespace CalTrack.Application.Common;

// Zwei Fehlerarten der Anwendungsschicht.
// Die API übersetzt sie später in passende HTTP-Statuscodes.

/// <summary>
/// Etwas wurde nicht gefunden, zum Beispiel ein Gerät mit unbekannter Id.
/// Wird zu HTTP 404 (Not Found).
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string what, Guid id)
        : base($"{what} mit der Id {id} wurde nicht gefunden.")
    {
    }
}

/// <summary>
/// Die Anfrage passt nicht zum aktuellen Datenbestand.
/// Beispiel: Die Inventarnummer gibt es schon.
/// Wird zu HTTP 409 (Conflict).
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
