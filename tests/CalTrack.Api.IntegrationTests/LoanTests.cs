using System.Net;
using CalTrack.Api.IntegrationTests.Infrastructure;
using CalTrack.Application.Common;
using CalTrack.Application.Devices;
using CalTrack.Application.Loans;
using CalTrack.Domain.Devices;
using Microsoft.AspNetCore.Mvc;

namespace CalTrack.Api.IntegrationTests;

/// <summary>
/// Tests für Ausleihe und Rückgabe über die echte API und Datenbank.
/// </summary>
[Collection("api")]
public class LoanTests(CalTrackApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Ausleihe_und_Rueckgabe_vollstaendig()
    {
        var device = await CreateDeviceAsync();
        var employee = await LoginAsync(TestUsers.Employee);

        // Ausleihen
        var lend = await PostAsync(employee, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(14)));
        Assert.Equal(HttpStatusCode.Created, lend.StatusCode);

        var details = await ReadAsync<DeviceDetails>(await employee.GetAsync($"/api/devices/{device.Id}"));
        Assert.Equal(DeviceStatus.OnLoan, details.Status);
        Assert.NotNull(details.OpenLoan);

        // Erscheint in "meine Ausleihen"
        var mine = await ReadAsync<PagedResult<LoanListItem>>(await employee.GetAsync("/api/loans/mine?openOnly=true"));
        Assert.Contains(mine.Items, l => l.DeviceId == device.Id && l.UserEmail == TestUsers.Employee);

        // Zurückgeben
        var giveBack = await employee.PostAsync($"/api/devices/{device.Id}/return", null);
        Assert.Equal(HttpStatusCode.OK, giveBack.StatusCode);
        var loan = await ReadAsync<LoanDto>(giveBack);
        Assert.Equal(Today, loan.ReturnedOn);

        details = await ReadAsync<DeviceDetails>(await employee.GetAsync($"/api/devices/{device.Id}"));
        Assert.Equal(DeviceStatus.Available, details.Status);
        Assert.Null(details.OpenLoan);
    }

    [Fact]
    public async Task Nie_kalibriertes_Geraet_wird_mit_Grund_abgelehnt()
    {
        var device = await CreateDeviceAsync(calibrated: false);
        var employee = await LoginAsync(TestUsers.Employee);

        var response = await PostAsync(employee, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(7)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsync<ProblemDetails>(response);
        Assert.Equal("Das Gerät wurde noch nie kalibriert.", problem.Detail);
    }

    [Fact]
    public async Task Ausgeliehenes_Geraet_kann_nicht_zweimal_ausgeliehen_werden()
    {
        var device = await CreateDeviceAsync();
        var employee = await LoginAsync(TestUsers.Employee);
        var colleague = await LoginAsync(TestUsers.Colleague);
        await PostAsync(employee, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(7)));

        var second = await PostAsync(colleague, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(7)));

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Fremde_Ausleihe_darf_nur_die_Laborleitung_zurueckgeben()
    {
        var device = await CreateDeviceAsync();
        var employee = await LoginAsync(TestUsers.Employee);
        var colleague = await LoginAsync(TestUsers.Colleague);
        var lab = await LoginAsync(TestUsers.LabManager);
        await PostAsync(employee, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(7)));

        var byColleague = await colleague.PostAsync($"/api/devices/{device.Id}/return", null);
        var byLab = await lab.PostAsync($"/api/devices/{device.Id}/return", null);

        Assert.Equal(HttpStatusCode.Forbidden, byColleague.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byLab.StatusCode);
    }

    [Fact]
    public async Task Ausleihe_laenger_als_90_Tage_wird_abgelehnt()
    {
        var device = await CreateDeviceAsync();
        var employee = await LoginAsync(TestUsers.Employee);

        var response = await PostAsync(employee, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(91)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Ueberfaellige_Ausleihe_erscheint_in_der_Liste_der_Laborleitung()
    {
        var device = await CreateDeviceAsync();
        var employee = await LoginAsync(TestUsers.Employee);
        await PostAsync(employee, $"/api/devices/{device.Id}/loan", new LendDeviceRequest(Today.AddDays(3)));

        // Die Testuhr 10 Tage vorstellen. Zurückdrehen kann FakeTimeProvider nicht.
        // Das ist in Ordnung: Alle anderen Tests rechnen mit "Today" relativ zur Testuhr.
        Factory.Clock.Advance(TimeSpan.FromDays(10));

        // Wichtig: Anmelde-Tokens gelten nur 1 Stunde und Identity benutzt dieselbe Uhr.
        // Nach 10 Tagen sind die alten Tokens abgelaufen. Darum neu anmelden.
        employee = await LoginAsync(TestUsers.Employee);
        var lab = await LoginAsync(TestUsers.LabManager);

        var overdue = await ReadAsync<PagedResult<LoanListItem>>(await lab.GetAsync("/api/loans?overdueOnly=true"));
        var item = Assert.Single(overdue.Items, l => l.DeviceId == device.Id);
        Assert.True(item.IsOverdue);

        // Aufräumen: Gerät zurückgeben
        await employee.PostAsync($"/api/devices/{device.Id}/return", null);
    }

    [Fact]
    public async Task Mitarbeitende_sehen_nicht_alle_Ausleihen()
    {
        var employee = await LoginAsync(TestUsers.Employee);

        var response = await employee.GetAsync("/api/loans");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
