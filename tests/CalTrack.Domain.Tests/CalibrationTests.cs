using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Common;

namespace CalTrack.Domain.Tests;

// Jeder Test folgt demselben Muster:
// Arrange = vorbereiten, Act = ausführen, Assert = Ergebnis prüfen.
public class CalibrationTests
{
    [Fact]
    public void Naechste_Faelligkeit_ist_Kalibrierdatum_plus_Intervall()
    {
        // Arrange
        var device = TestData.NewDevice(intervalMonths: 12);
        var calibratedOn = new DateOnly(2027, 1, 15);

        // Act
        var record = device.RecordCalibration(calibratedOn, CalibrationResult.Passed, "Prüflabor", TestData.Today);

        // Assert
        Assert.Equal(new DateOnly(2028, 1, 15), record.NextDueOn);
        Assert.Equal(new DateOnly(2028, 1, 15), device.NextCalibrationDueOn);
    }

    [Fact]
    public void Kalibrierung_in_der_Zukunft_ist_verboten()
    {
        var device = TestData.NewDevice();
        var tomorrow = TestData.Today.AddDays(1);

        // Assert.Throws prüft, dass genau dieser Fehler geworfen wird.
        Assert.Throws<DomainException>(() =>
            device.RecordCalibration(tomorrow, CalibrationResult.Passed, "Prüflabor", TestData.Today));
    }

    [Fact]
    public void Am_Faelligkeitstag_ist_die_Kalibrierung_noch_gueltig_am_Tag_danach_nicht_mehr()
    {
        var device = TestData.NewDevice(intervalMonths: 6);
        device.RecordCalibration(new DateOnly(2026, 10, 1), CalibrationResult.Passed, "Prüflabor", TestData.Today);

        // Fällig am 01.04.2027
        Assert.True(device.HasValidCalibrationOn(new DateOnly(2027, 4, 1)));
        Assert.False(device.HasValidCalibrationOn(new DateOnly(2027, 4, 2)));
    }

    [Fact]
    public void Es_zaehlt_immer_die_neueste_Kalibrierung()
    {
        var device = TestData.NewDevice();
        device.RecordCalibration(new DateOnly(2027, 1, 10), CalibrationResult.Passed, "Labor A", TestData.Today);
        device.RecordCalibration(new DateOnly(2027, 3, 1), CalibrationResult.Failed, "Labor B", TestData.Today);

        Assert.Equal(CalibrationResult.Failed, device.LatestCalibration!.Result);
        Assert.False(device.HasValidCalibrationOn(TestData.Today));
    }

    [Theory]
    // [InlineData] führt denselben Test mit verschiedenen Werten aus.
    // Werte: Tage bis zur Fälligkeit, Warnfrist, erwartetes Ergebnis
    [InlineData(10, 30, true)]   // in 10 Tagen fällig, Warnfrist 30 Tage -> bald fällig
    [InlineData(45, 30, false)]  // in 45 Tagen fällig -> noch nicht bald
    [InlineData(0, 30, true)]    // heute fällig -> bald fällig
    public void Bald_faellig_beruecksichtigt_die_Warnfrist(int daysUntilDue, int warningDays, bool expected)
    {
        // Intervall 3 Monate. Das Kalibrierdatum wird so gewählt, dass die Fälligkeit genau passt.
        var device = TestData.NewDevice(intervalMonths: 3);
        var dueOn = TestData.Today.AddDays(daysUntilDue);
        device.RecordCalibration(dueOn.AddMonths(-3), CalibrationResult.Passed, "Prüflabor", TestData.Today);

        Assert.Equal(expected, device.IsCalibrationDueSoon(TestData.Today, warningDays));
    }
}
