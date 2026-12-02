namespace CalTrack.Domain.Common;

/// <summary>
/// Fehler, wenn eine Geschäftsregel verletzt wird.
/// Beispiel: Jemand will ein Gerät ausleihen, dessen Kalibrierung abgelaufen ist.
/// Später übersetzt die API diesen Fehler in eine verständliche Antwort (HTTP 400 oder 409).
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
