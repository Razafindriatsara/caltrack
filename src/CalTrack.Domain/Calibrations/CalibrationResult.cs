namespace CalTrack.Domain.Calibrations;

/// <summary>
/// Ergebnis einer Kalibrierung.
/// </summary>
public enum CalibrationResult
{
    /// <summary>Das Gerät misst innerhalb der erlaubten Toleranz.</summary>
    Passed = 0,

    /// <summary>Das Gerät misst zu ungenau und darf nicht benutzt werden.</summary>
    Failed = 1
}
