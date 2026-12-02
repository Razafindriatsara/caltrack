using CalTrack.Domain.Common;

namespace CalTrack.Domain.Devices;

/// <summary>
/// Ort, an dem ein Gerät normalerweise steht, zum Beispiel "Gebäude A, Raum 1.12".
/// </summary>
public sealed class Location : Entity
{
    public string Building { get; private set; } = string.Empty;

    public string Room { get; private set; } = string.Empty;

    // Nur für EF Core.
    private Location()
    {
    }

    public Location(string building, string room)
    {
        Building = Guard.NotEmpty(building, "Gebäude");
        Room = Guard.NotEmpty(room, "Raum");
    }

    /// <summary>
    /// Lesbare Form für Listen und Oberflächen, zum Beispiel "A / 1.12".
    /// </summary>
    public override string ToString() => $"{Building} / {Room}";
}
