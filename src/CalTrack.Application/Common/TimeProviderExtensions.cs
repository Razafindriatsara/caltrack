namespace CalTrack.Application.Common;

/// <summary>
/// Kleine Hilfe, um aus dem TimeProvider das heutige Datum zu holen.
/// </summary>
public static class TimeProviderExtensions
{
    /// <summary>
    /// Heutiges Datum in der Zeitzone des Servers (bei uns Europe/Berlin).
    /// DateOnly hat keine Uhrzeit. Für Kalibrierungen reicht der Tag.
    /// </summary>
    public static DateOnly Today(this TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
