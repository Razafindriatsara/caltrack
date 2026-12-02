using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CalTrack.Application.Devices;
using CalTrack.Application.DeviceTypes;
using CalTrack.Application.Locations;
using CalTrack.Domain.Calibrations;

namespace CalTrack.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Gemeinsame Hilfen für alle Integrationstests:
/// anmelden, JSON lesen und Testdaten über die API anlegen.
/// </summary>
public abstract class ApiTestBase(CalTrackApiFactory factory)
{
    protected CalTrackApiFactory Factory { get; } = factory;

    /// <summary>Gleiche JSON-Einstellungen wie die API: camelCase und Enums als Text.</summary>
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Heute laut fester Testuhr.</summary>
    protected DateOnly Today => DateOnly.FromDateTime(Factory.Clock.GetLocalNow().DateTime);

    /// <summary>HTTP-Client ohne Anmeldung.</summary>
    protected HttpClient Anonymous() => Factory.CreateClient();

    /// <summary>
    /// Meldet sich über /api/auth/login an und gibt einen Client zurück,
    /// der das Token bei jeder Anfrage mitschickt.
    /// </summary>
    protected async Task<HttpClient> LoginAsync(string email, string password = CalTrackApiFactory.Password)
    {
        var client = Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var token = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    /// <summary>
    /// Liest den Antworttext als Objekt vom Typ T.
    /// Bei einem Fehlerstatus (außer 400) bricht der Test mit Statuscode und Antworttext ab.
    /// Das macht Fehler sofort verständlich, statt später an einer leeren Liste zu scheitern.
    /// 400 ist erlaubt, weil manche Tests genau die Fehlerantwort lesen wollen.
    /// </summary>
    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Unerwartete Antwort {(int)response.StatusCode} {response.StatusCode}: {body}");
        }

        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    /// <summary>Schickt T als JSON.</summary>
    protected static Task<HttpResponseMessage> PostAsync<T>(HttpClient client, string url, T body) =>
        client.PostAsJsonAsync(url, body, Json);

    /// <summary>Eindeutige Inventarnummer, damit sich Tests nicht in die Quere kommen.</summary>
    protected static string NewInventoryNumber() => $"T-{Guid.NewGuid():N}"[..14].ToUpperInvariant();

    /// <summary>
    /// Legt als Laborleitung eine Geräteart, einen Standort und ein Gerät an.
    /// Optional wird das Gerät gleich kalibriert.
    /// </summary>
    protected async Task<DeviceDetails> CreateDeviceAsync(bool calibrated = true)
    {
        var lab = await LoginAsync(TestUsers.LabManager);
        var unique = Guid.NewGuid().ToString("N")[..8];

        var type = await ReadAsync<DeviceTypeDto>(
            await PostAsync(lab, "/api/device-types", new CreateDeviceTypeRequest($"Typ {unique}", 12)));
        var location = await ReadAsync<LocationDto>(
            await PostAsync(lab, "/api/locations", new CreateLocationRequest("T", unique)));

        var created = await PostAsync(lab, "/api/devices", new CreateDeviceRequest(
            NewInventoryNumber(), "Testgerät", "Testhersteller", $"SN-{unique}", type.Id, location.Id));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var device = await ReadAsync<DeviceDetails>(created);

        if (calibrated)
        {
            var calibration = await PostAsync(lab, $"/api/devices/{device.Id}/calibrations",
                new RecordCalibrationRequest(Today.AddDays(-5), CalibrationResult.Passed, "Testlabor"));
            Assert.Equal(HttpStatusCode.Created, calibration.StatusCode);
        }

        return device;
    }

    private sealed record LoginResponse(string AccessToken);
}
