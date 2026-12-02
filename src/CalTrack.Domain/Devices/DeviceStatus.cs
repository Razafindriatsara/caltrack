namespace CalTrack.Domain.Devices;

/// <summary>
/// In welchem Zustand ist ein Gerät gerade?
/// </summary>
public enum DeviceStatus
{
    /// <summary>Das Gerät steht im Lager und kann ausgeliehen werden.</summary>
    Available = 0,

    /// <summary>Das Gerät ist gerade bei jemandem ausgeliehen.</summary>
    OnLoan = 1,

    /// <summary>Das Gerät wird nicht mehr benutzt (ausgemustert).</summary>
    Retired = 2
}
