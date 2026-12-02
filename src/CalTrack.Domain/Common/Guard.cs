namespace CalTrack.Domain.Common;

/// <summary>
/// Kleine Hilfsmethoden, die Eingaben prüfen.
/// So steht die gleiche Prüfung nicht in jeder Klasse noch einmal.
/// </summary>
internal static class Guard
{
    /// <summary>
    /// Prüft, dass ein Text nicht leer ist, und gibt ihn ohne Leerzeichen am Rand zurück.
    /// </summary>
    public static string NotEmpty(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} darf nicht leer sein.");
        }

        return value.Trim();
    }

    /// <summary>
    /// Prüft, dass eine Zahl größer als null ist.
    /// </summary>
    public static int Positive(int value, string fieldName)
    {
        if (value <= 0)
        {
            throw new DomainException($"{fieldName} muss größer als 0 sein.");
        }

        return value;
    }
}
