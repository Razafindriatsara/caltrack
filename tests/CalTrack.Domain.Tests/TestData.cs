using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Devices;

namespace CalTrack.Domain.Tests;

/// <summary>
/// Hilfsmethoden, die Testobjekte erzeugen.
/// So muss nicht jeder Test ein Gerät von Hand zusammenbauen.
/// </summary>
internal static class TestData
{
    /// <summary>Ein festes "Heute" für alle Tests. Damit sind die Tests jeden Tag gleich.</summary>
    public static readonly DateOnly Today = new(2027, 3, 15);

    /// <summary>Erzeugt ein neues Gerät mit einem Kalibrierintervall von 12 Monaten.</summary>
    public static Device NewDevice(int intervalMonths = 12) =>
        new(
            inventoryNumber: "INV-0001",
            name: "Oszilloskop",
            manufacturer: "Beispiel GmbH",
            serialNumber: "SN-123",
            deviceType: new DeviceType("Oszilloskop", intervalMonths),
            location: new Location("A", "1.12"));

    /// <summary>Erzeugt ein Gerät, das gestern erfolgreich kalibriert wurde.</summary>
    public static Device CalibratedDevice()
    {
        var device = NewDevice();
        device.RecordCalibration(Today.AddDays(-1), CalibrationResult.Passed, "Prüflabor", Today);
        return device;
    }
}
