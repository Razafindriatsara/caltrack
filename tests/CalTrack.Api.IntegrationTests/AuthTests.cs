using System.Net;
using System.Net.Http.Json;
using CalTrack.Api.IntegrationTests.Infrastructure;
using CalTrack.Application.Devices;
using CalTrack.Application.Users;

namespace CalTrack.Api.IntegrationTests;

/// <summary>
/// Tests für Anmeldung und Rollen: Wer darf was?
/// </summary>
[Collection("api")]
public class AuthTests(CalTrackApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Health_ist_ohne_Anmeldung_erreichbar()
    {
        var response = await Anonymous().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Geraeteliste_ohne_Anmeldung_ergibt_401()
    {
        var response = await Anonymous().GetAsync("/api/devices");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Falsches_Passwort_ergibt_401()
    {
        var response = await Anonymous().PostAsJsonAsync("/api/auth/login",
            new { email = TestUsers.Employee, password = "falsch" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Mitarbeitende_duerfen_lesen_aber_keine_Geraete_anlegen()
    {
        var employee = await LoginAsync(TestUsers.Employee);

        var list = await employee.GetAsync("/api/devices");
        var create = await PostAsync(employee, "/api/devices", new CreateDeviceRequest(
            "T-VERBOTEN", "X", "X", "X", Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Benutzerverwaltung_nur_fuer_Admin()
    {
        var lab = await LoginAsync(TestUsers.LabManager);
        var admin = await LoginAsync(TestUsers.Admin);

        Assert.Equal(HttpStatusCode.Forbidden, (await lab.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/users")).StatusCode);
    }

    [Fact]
    public async Task Neue_Benutzer_sind_gesperrt_bis_ein_Admin_eine_Rolle_vergibt()
    {
        // Arrange: neuen Benutzer registrieren
        var email = $"neu-{Guid.NewGuid():N}@test.local";
        var register = await Anonymous().PostAsJsonAsync("/api/auth/register",
            new { email, password = CalTrackApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        // Ohne Rolle: angemeldet, aber nichts erlaubt
        var newUser = await LoginAsync(email);
        Assert.Equal(HttpStatusCode.Forbidden, (await newUser.GetAsync("/api/devices")).StatusCode);

        // Act: Admin vergibt die Rolle Employee
        var admin = await LoginAsync(TestUsers.Admin);
        var users = await ReadAsync<List<UserDto>>(await admin.GetAsync("/api/users"));
        var id = users.Single(u => u.Email == email).Id;
        var setRole = await admin.PutAsJsonAsync($"/api/users/{id}/role", new ChangeRoleRequest("Employee"));
        Assert.Equal(HttpStatusCode.OK, setRole.StatusCode);

        // Assert: Nach neuer Anmeldung steht die Rolle im Token, Lesen klappt
        var again = await LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/devices")).StatusCode);
    }

    [Fact]
    public async Task Unbekannte_Rolle_wird_abgelehnt()
    {
        var admin = await LoginAsync(TestUsers.Admin);
        var users = await ReadAsync<List<UserDto>>(await admin.GetAsync("/api/users"));
        var id = users.Single(u => u.Email == TestUsers.Colleague).Id;

        var response = await admin.PutAsJsonAsync($"/api/users/{id}/role", new ChangeRoleRequest("Chef"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
