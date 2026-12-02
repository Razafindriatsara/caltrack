using CalTrack.Domain.Common;

namespace CalTrack.Domain.Devices;

/// <summary>
/// Art eines Geräts, zum Beispiel "Oszilloskop" oder "Multimeter".
/// Die Art legt fest, wie oft ein Gerät kalibriert werden muss.
/// </summary>
public sealed class DeviceType : Entity
{
    /// <summary>Name der Geräteart, zum Beispiel "Spektrumanalysator".</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Nach wie vielen Monaten muss ein Gerät dieser Art wieder kalibriert werden?
    /// Beispiel: 12 bedeutet einmal im Jahr.
    /// </summary>
    public int CalibrationIntervalMonths { get; private set; }

    // Leerer Konstruktor nur für Entity Framework Core.
    // EF Core braucht ihn, um Objekte aus der Datenbank zu laden.
    private DeviceType()
    {
    }

    public DeviceType(string name, int calibrationIntervalMonths)
    {
        Name = Guard.NotEmpty(name, "Name der Geräteart");
        CalibrationIntervalMonths = Guard.Positive(calibrationIntervalMonths, "Kalibrierintervall");
    }

    /// <summary>
    /// Ändert das Kalibrierintervall, zum Beispiel wenn eine neue Norm gilt.
    /// </summary>
    public void ChangeCalibrationInterval(int months)
    {
        CalibrationIntervalMonths = Guard.Positive(months, "Kalibrierintervall");
    }
}
