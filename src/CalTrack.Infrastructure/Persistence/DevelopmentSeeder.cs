using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Devices;
using Microsoft.EntityFrameworkCore;

namespace CalTrack.Infrastructure.Persistence;

/// <summary>
/// Füllt eine leere Datenbank mit Beispieldaten.
/// Läuft nur beim Entwickeln, damit man die API sofort ausprobieren kann.
/// Die Daten sind so gewählt, dass jeder Fall einmal vorkommt:
/// gültig, bald fällig, abgelaufen, nicht bestanden, nie kalibriert.
/// </summary>
public static class DevelopmentSeeder
{
    public static async Task SeedAsync(CalTrackDbContext db, DateOnly today, CancellationToken ct = default)
    {
        // Schon Daten da? Dann nichts tun. So kann die Methode bei jedem Start laufen.
        if (await db.DeviceTypes.AnyAsync(ct))
        {
            return;
        }

        // Gerätearten mit typischen Intervallen
        var oscilloscope = new DeviceType("Oszilloskop", 12);
        var multimeter = new DeviceType("Multimeter", 12);
        var spectrumAnalyzer = new DeviceType("Spektrumanalysator", 24);
        var powerSupply = new DeviceType("Netzteil", 36);

        // Standorte
        var lab = new Location("A", "1.12");
        var store = new Location("A", "Lager");
        var rfLab = new Location("B", "2.04");

        db.AddRange(oscilloscope, multimeter, spectrumAnalyzer, powerSupply, lab, store, rfLab);

        // Geräte. Hersteller sind erfunden.
        var d1 = new Device("INV-0001", "Oszilloskop 4 Kanal, 200 MHz", "Beispiel Messtechnik", "OSC-10021", oscilloscope, lab);
        var d2 = new Device("INV-0002", "Digitalmultimeter 6,5 Stellen", "Muster Instruments", "DMM-55310", multimeter, store);
        var d3 = new Device("INV-0003", "Spektrumanalysator 9 kHz bis 6 GHz", "Beispiel Messtechnik", "SPA-00477", spectrumAnalyzer, rfLab);
        var d4 = new Device("INV-0004", "Labornetzteil 3 x 30 V", "Muster Instruments", "PSU-88120", powerSupply, store);
        var d5 = new Device("INV-0005", "Handmultimeter", "Muster Instruments", "DMM-12004", multimeter, lab);

        // Kalibrierungen relativ zu heute, damit die Beispiele immer passen.
        d1.RecordCalibration(today.AddMonths(-2), CalibrationResult.Passed, "Kalibrierlabor Süd", today);   // gültig
        d2.RecordCalibration(today.AddMonths(-12).AddDays(20), CalibrationResult.Passed, "Kalibrierlabor Süd", today); // in 20 Tagen fällig
        d3.RecordCalibration(today.AddMonths(-25), CalibrationResult.Passed, "Kalibrierlabor Nord", today);  // abgelaufen
        d4.RecordCalibration(today.AddDays(-10), CalibrationResult.Failed, "Kalibrierlabor Süd", today);     // nicht bestanden
        // d5 wurde noch nie kalibriert.

        db.Devices.AddRange(d1, d2, d3, d4, d5);
        await db.SaveChangesAsync(ct);
    }
}
