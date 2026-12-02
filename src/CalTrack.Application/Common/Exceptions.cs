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
        : this(what, id.ToString())
    {
    }

    // Zweite Variante für Ids, die Texte sind (zum Beispiel Benutzer-Ids von Identity).
    public NotFoundException(string what, string id)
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

/// <summary>
/// Der Benutzer ist angemeldet, darf diese Aktion aber nicht ausführen.
/// Beispiel: Jemand will ein Gerät zurückgeben, das eine andere Person ausgeliehen hat.
/// Wird zu HTTP 403 (Forbidden).
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message)
    {
    }
}
