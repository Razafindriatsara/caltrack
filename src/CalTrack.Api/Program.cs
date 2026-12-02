// Startpunkt der Web-API.
// Hier wird die Anwendung zusammengebaut: erst die Dienste registrieren, dann die Endpunkte festlegen.

using System.Text.Json.Serialization;
using CalTrack.Api.Auth;
using CalTrack.Api.Endpoints;
using CalTrack.Api.ErrorHandling;
using CalTrack.Api.OpenApi;
using CalTrack.Application;
using CalTrack.Application.Common;
using CalTrack.Application.Security;
using CalTrack.Infrastructure;
using CalTrack.Infrastructure.Identity;
using CalTrack.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Dienste registrieren ---------------------------------------------

// Unsere eigenen Schichten. Die Details stehen in den jeweiligen DependencyInjection.cs.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Anmeldung, Rollen und Berechtigungsregeln (siehe Auth/AuthSetup.cs).
builder.Services.AddCalTrackAuth();

// TimeProvider liefert die aktuelle Zeit.
// Wir holen "heute" immer über diesen Dienst und nie direkt über DateTime.Now.
// Grund: In Tests kann man so ein festes Datum einsetzen.
builder.Services.AddSingleton(TimeProvider.System);

// Aufzählungen (enum) als Text im JSON: "Available" statt 0.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Einheitliche Fehlerantworten (ProblemDetails) und unser zentraler Fehlerbehandler.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// OpenAPI beschreibt alle Endpunkte maschinenlesbar (/openapi/v1.json).
// Der Transformer trägt die Anmeldung per Bearer-Token ein.
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());

var app = builder.Build();

// --- 2. Ablauf einer Anfrage festlegen ------------------------------------

// Muss früh stehen, damit Fehler aus allen späteren Schritten abgefangen werden.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    // API-Doku nur beim Entwickeln:
    // /openapi/v1.json ist die Beschreibung, /scalar ist eine Oberfläche zum Ausprobieren.
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("CalTrack API"));

    // Datenbank auf den neuesten Stand bringen, Rollen, Testbenutzer und Beispieldaten anlegen.
    // Im echten Betrieb macht man Migrationen bewusst als eigenen Schritt, nicht beim Start.
    await PrepareDevelopmentDatabaseAsync(app);
}

app.UseHttpsRedirection();

// Erst feststellen, WER anfragt (Token prüfen), dann, OB er darf.
// Die Reihenfolge ist wichtig.
app.UseAuthentication();
app.UseAuthorization();

// --- 3. Endpunkte ----------------------------------------------------------

// Einfacher Gesundheitscheck, ohne Anmeldung. Docker und das Hosting fragen ihn ab.
app.MapGet("/health", (TimeProvider clock) => Results.Ok(new
{
    status = "ok",
    serverTime = clock.GetLocalNow()
}))
.WithTags("System")
.AllowAnonymous();

// Fertige Endpunkte von Identity: /api/auth/register, /api/auth/login, /api/auth/refresh, ...
app.MapGroup("/api/auth")
    .WithTags("Anmeldung")
    .MapIdentityApi<AppUser>();

app.MapDeviceTypeEndpoints();
app.MapLocationEndpoints();
app.MapDeviceEndpoints();
app.MapLoanEndpoints();
app.MapUserEndpoints();

app.Run();

// Bereitet die Datenbank für die Entwicklung vor.
// "static" und am Ende der Datei: eine lokale Funktion, die nur hier gebraucht wird.
static async Task PrepareDevelopmentDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    var db = services.GetRequiredService<CalTrackDbContext>();
    await db.Database.MigrateAsync();

    // Rollen anlegen
    await IdentitySeeder.EnsureRolesAsync(services.GetRequiredService<RoleManager<IdentityRole>>());

    // Testbenutzer anlegen. Das Passwort steht in appsettings.Development.json.
    var password = app.Configuration["DevUsers:Password"]
        ?? throw new InvalidOperationException("DevUsers:Password fehlt in appsettings.Development.json.");
    var users = services.GetRequiredService<UserManager<AppUser>>();
    await IdentitySeeder.EnsureUserAsync(users, "admin@caltrack.local", password, Roles.Admin);
    await IdentitySeeder.EnsureUserAsync(users, "laborleitung@caltrack.local", password, Roles.LabManager);
    await IdentitySeeder.EnsureUserAsync(users, "mitarbeiter@caltrack.local", password, Roles.Employee);
    await IdentitySeeder.EnsureUserAsync(users, "kollegin@caltrack.local", password, Roles.Employee);

    // Beispielgeräte
    await DevelopmentSeeder.SeedAsync(db, TimeProvider.System.Today());
}

// Diese leere Klasse macht "Program" für Integrationstests sichtbar (WebApplicationFactory).
public partial class Program;
