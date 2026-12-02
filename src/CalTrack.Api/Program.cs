// Startpunkt der Web-API.
// Hier wird die Anwendung zusammengebaut: erst die Dienste registrieren, dann die Endpunkte festlegen.

using System.Text.Json.Serialization;
using CalTrack.Api.Endpoints;
using CalTrack.Api.ErrorHandling;
using CalTrack.Application;
using CalTrack.Application.Common;
using CalTrack.Infrastructure;
using CalTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// --- 1. Dienste registrieren ---------------------------------------------

// Unsere eigenen Schichten. Die Details stehen in den jeweiligen DependencyInjection.cs.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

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
builder.Services.AddOpenApi();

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

    // Datenbank auf den neuesten Stand bringen und Beispieldaten anlegen.
    // Im echten Betrieb macht man Migrationen bewusst als eigenen Schritt, nicht beim Start.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<CalTrackDbContext>();
    await db.Database.MigrateAsync();
    await DevelopmentSeeder.SeedAsync(db, TimeProvider.System.Today());
}

app.UseHttpsRedirection();

// --- 3. Endpunkte ----------------------------------------------------------

// Einfacher Gesundheitscheck. Docker und das Hosting fragen ihn ab,
// um zu sehen, ob die Anwendung läuft.
app.MapGet("/health", (TimeProvider clock) => Results.Ok(new
{
    status = "ok",
    serverTime = clock.GetLocalNow()
}))
.WithTags("System");

app.MapDeviceTypeEndpoints();
app.MapLocationEndpoints();
app.MapDeviceEndpoints();

app.Run();

// Diese leere Klasse macht "Program" für Integrationstests sichtbar (WebApplicationFactory).
public partial class Program;
