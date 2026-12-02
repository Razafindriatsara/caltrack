namespace CalTrack.Domain.Common;

/// <summary>
/// Basisklasse für alle Entitäten.
/// Eine Entität ist ein Objekt mit eigener Identität, zum Beispiel ein Gerät.
/// Zwei Geräte mit gleichem Namen sind trotzdem verschieden, weil ihre Id verschieden ist.
/// </summary>
public abstract class Entity
{
    /// <summary>
    /// Eindeutige Kennung. Sie wird einmal beim Anlegen erzeugt und ändert sich nie.
    /// </summary>
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
