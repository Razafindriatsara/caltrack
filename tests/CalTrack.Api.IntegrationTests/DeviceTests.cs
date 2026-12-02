using System.Net;
using CalTrack.Api.IntegrationTests.Infrastructure;
using CalTrack.Application.Common;
using CalTrack.Application.Devices;
using CalTrack.Domain.Calibrations;
using Microsoft.AspNetCore.Http;

namespace CalTrack.Api.IntegrationTests;

/// <summary>
/// Tests für Geräte und Kalibrierungen über die echte API und Datenbank.
/// </summary>
[Collection("api")]
public class DeviceTests(CalTrackApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Angelegtes_Geraet_ist_ueber_die_Suche_auffindbar()
    {
        var device = await CreateDeviceAsync();
        var employee = await LoginAsync(TestUsers.Employee);

        var page = await ReadAsync<PagedResult<DeviceListItem>>(
            await employee.GetAsync($"/api/devices?search={device.InventoryNumber.ToLowerInvariant()}"));

        // Suche ignoriert Groß- und Kleinschreibung
        var item = Assert.Single(page.Items);
        Assert.Equal(device.Id, item.Id);
        Assert.True(item.CalibrationValid);
    }

    [Fact]
    public async Task Doppelte_Inventarnummer_ergibt_409()
    {
        var device = await CreateDeviceAsync(calibrated: false);
        var lab = await LoginAsync(TestUsers.LabManager);

        var response = await PostAsync(lab, "/api/devices", new CreateDeviceRequest(
            device.InventoryNumber, "Kopie", "X", "X", device.DeviceTypeId, device.LocationId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Ungueltige_Eingaben_ergeben_400_mit_allen_Feldfehlern()
    {
        var lab = await LoginAsync(TestUsers.LabManager);

        var response = await PostAsync(lab, "/api/devices", new CreateDeviceRequest(
            "klein geschrieben", "", "", "", Guid.Empty, Guid.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsync<HttpValidationProblemDetails>(response);

        // Alle Fehler kommen auf einmal zurück, nicht nur der erste.
        Assert.Contains("InventoryNumber", problem.Errors.Keys);
        Assert.Contains("Name", problem.Errors.Keys);
        Assert.Contains("DeviceTypeId", problem.Errors.Keys);
        Assert.Contains("LocationId", problem.Errors.Keys);
    }

    [Fact]
    public async Task Kalibrierung_berechnet_die_naechste_Faelligkeit()
    {
        var device = await CreateDeviceAsync(calibrated: false);
        var lab = await LoginAsync(TestUsers.LabManager);

        var response = await PostAsync(lab, $"/api/devices/{device.Id}/calibrations",
            new RecordCalibrationRequest(new DateOnly(2027, 3, 1), CalibrationResult.Passed, "Testlabor"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var calibration = await ReadAsync<CalibrationDto>(response);
        Assert.Equal(new DateOnly(2028, 3, 1), calibration.NextDueOn);   // Intervall 12 Monate
    }

    [Fact]
    public async Task Kalibrierung_in_der_Zukunft_ergibt_400()
    {
        var device = await CreateDeviceAsync(calibrated: false);
        var lab = await LoginAsync(TestUsers.LabManager);

        var response = await PostAsync(lab, $"/api/devices/{device.Id}/calibrations",
            new RecordCalibrationRequest(Today.AddDays(1), CalibrationResult.Passed, "Testlabor"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unbekanntes_Geraet_ergibt_404()
    {
        var employee = await LoginAsync(TestUsers.Employee);

        var response = await employee.GetAsync($"/api/devices/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
