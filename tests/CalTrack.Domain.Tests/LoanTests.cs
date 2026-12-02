using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Common;
using CalTrack.Domain.Devices;

namespace CalTrack.Domain.Tests;

public class LoanTests
{
    private static readonly DateOnly InTwoWeeks = TestData.Today.AddDays(14);

    [Fact]
    public void Kalibriertes_freies_Geraet_kann_ausgeliehen_werden()
    {
        var device = TestData.CalibratedDevice();

        var loan = device.Lend("user-1", TestData.Today, InTwoWeeks);

        Assert.Equal(DeviceStatus.OnLoan, device.Status);
        Assert.True(loan.IsOpen);
        Assert.Same(loan, device.OpenLoan);
    }

    [Fact]
    public void Nie_kalibriertes_Geraet_ist_gesperrt()
    {
        var device = TestData.NewDevice();

        var (allowed, reason) = device.CanBeLoanedOn(TestData.Today);

        Assert.False(allowed);
        Assert.Equal("Das Gerät wurde noch nie kalibriert.", reason);
    }

    [Fact]
    public void Nicht_bestandene_Kalibrierung_sperrt_die_Ausleihe()
    {
        var device = TestData.NewDevice();
        device.RecordCalibration(TestData.Today, CalibrationResult.Failed, "Prüflabor", TestData.Today);

        var ex = Assert.Throws<DomainException>(() => device.Lend("user-1", TestData.Today, InTwoWeeks));
        Assert.Equal("Die letzte Kalibrierung ist nicht bestanden.", ex.Message);
    }

    [Fact]
    public void Abgelaufene_Kalibrierung_sperrt_die_Ausleihe()
    {
        var device = TestData.NewDevice(intervalMonths: 1);
        // Vor drei Monaten kalibriert, Intervall 1 Monat -> längst abgelaufen.
        device.RecordCalibration(TestData.Today.AddMonths(-3), CalibrationResult.Passed, "Prüflabor", TestData.Today);

        var (allowed, reason) = device.CanBeLoanedOn(TestData.Today);

        Assert.False(allowed);
        Assert.Equal("Die Kalibrierung ist abgelaufen.", reason);
    }

    [Fact]
    public void Kalibrierung_muss_bis_zur_geplanten_Rueckgabe_reichen()
    {
        var device = TestData.NewDevice(intervalMonths: 1);
        // Kalibrierung läuft in 5 Tagen ab, die Ausleihe soll aber 14 Tage dauern.
        device.RecordCalibration(TestData.Today.AddDays(5).AddMonths(-1), CalibrationResult.Passed, "Prüflabor", TestData.Today);

        Assert.Throws<DomainException>(() => device.Lend("user-1", TestData.Today, InTwoWeeks));
    }

    [Fact]
    public void Ausgeliehenes_Geraet_kann_nicht_zweimal_ausgeliehen_werden()
    {
        var device = TestData.CalibratedDevice();
        device.Lend("user-1", TestData.Today, InTwoWeeks);

        var ex = Assert.Throws<DomainException>(() => device.Lend("user-2", TestData.Today, InTwoWeeks));
        Assert.Equal("Das Gerät ist schon ausgeliehen.", ex.Message);
    }

    [Fact]
    public void Nach_der_Rueckgabe_ist_das_Geraet_wieder_frei()
    {
        var device = TestData.CalibratedDevice();
        var loan = device.Lend("user-1", TestData.Today, InTwoWeeks);

        device.Return(TestData.Today.AddDays(3));

        Assert.Equal(DeviceStatus.Available, device.Status);
        Assert.False(loan.IsOpen);
        Assert.Null(device.OpenLoan);
    }

    [Fact]
    public void Rueckgabe_ohne_Ausleihe_ist_ein_Fehler()
    {
        var device = TestData.CalibratedDevice();

        Assert.Throws<DomainException>(() => device.Return(TestData.Today));
    }

    [Fact]
    public void Ueberfaellig_ist_eine_offene_Ausleihe_nach_dem_geplanten_Datum()
    {
        var device = TestData.CalibratedDevice();
        var loan = device.Lend("user-1", TestData.Today, InTwoWeeks);

        Assert.False(loan.IsOverdueOn(InTwoWeeks));
        Assert.True(loan.IsOverdueOn(InTwoWeeks.AddDays(1)));
    }

    [Fact]
    public void Ausgeliehenes_Geraet_kann_nicht_ausgemustert_werden()
    {
        var device = TestData.CalibratedDevice();
        device.Lend("user-1", TestData.Today, InTwoWeeks);

        Assert.Throws<DomainException>(() => device.Retire());
    }

    [Fact]
    public void Ausgemustertes_Geraet_ist_gesperrt()
    {
        var device = TestData.CalibratedDevice();
        device.Retire();

        var (allowed, _) = device.CanBeLoanedOn(TestData.Today);

        Assert.False(allowed);
        Assert.Throws<DomainException>(() =>
            device.RecordCalibration(TestData.Today, CalibrationResult.Passed, "Prüflabor", TestData.Today));
    }

    [Fact]
    public void Leere_Pflichtfelder_werden_abgelehnt()
    {
        var type = new DeviceType("Multimeter", 12);
        var location = new Location("A", "1.12");

        Assert.Throws<DomainException>(() => new Device("", "Name", "Hersteller", "SN", type, location));
        Assert.Throws<DomainException>(() => new DeviceType("Multimeter", 0));
    }
}
