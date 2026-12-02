using CalTrack.Application.Security;
using CalTrack.Infrastructure.Identity;
using CalTrack.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;

namespace CalTrack.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Startet die ECHTE API im Speicher, mit einer ECHTEN PostgreSQL-Datenbank.
///
/// WebApplicationFactory baut die App genau wie Program.cs, aber ohne echten Netzwerk-Port.
/// Die Tests schicken HTTP-Anfragen direkt an diese App.
///
/// Woher kommt die Datenbank?
/// - Normalfall: Testcontainers startet für die Tests einen eigenen PostgreSQL-Container in Docker
///   und löscht ihn danach wieder. Docker muss laufen.
/// - Ohne Docker: Umgebungsvariable CALTRACK_TEST_DB auf eine LEERE Testdatenbank setzen.
///   Achtung: Diese Datenbank wird zu Beginn gelöscht und neu angelegt.
/// </summary>
public sealed class CalTrackApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>Passwort aller Testbenutzer.</summary>
    public const string Password = "Test!Passwort1";

    /// <summary>
    /// Feste Uhr für alle Tests: 15.03.2027, 09:00 Uhr (UTC).
    /// So hängt kein Test vom echten Datum ab.
    /// </summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2027, 3, 15, 9, 0, 0, TimeSpan.Zero));

    private PostgreSqlContainer? _container;

    public async Task InitializeAsync()
    {
        // 1. Datenbank bereitstellen
        var connectionString = Environment.GetEnvironmentVariable("CALTRACK_TEST_DB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Eigener Datenbankname, nicht "postgres".
            // Grund: Weiter unten wird die Testdatenbank gelöscht und neu angelegt.
            // Die Standarddatenbank "postgres" lässt sich nicht löschen, solange man mit ihr verbunden ist.
            _container = new PostgreSqlBuilder("postgres:17")
                .WithDatabase("caltrack_test")
                .WithUsername("caltrack")
                .WithPassword("caltrack_test")
                .Build();
            await _container.StartAsync();
            connectionString = _container.GetConnectionString();
        }

        // Die API liest den Connection String beim Start aus der Konfiguration.
        // Eine Umgebungsvariable mit "__" entspricht dem Abschnitt "ConnectionStrings:CalTrack".
        Environment.SetEnvironmentVariable("ConnectionStrings__CalTrack", connectionString);

        // 2. Tabellen anlegen und Testbenutzer erzeugen
        // "Services" startet die App beim ersten Zugriff.
        using var scope = Services.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<CalTrackDbContext>();
        await db.Database.EnsureDeletedAsync();   // Reste aus früheren Läufen entfernen
        await db.Database.MigrateAsync();         // dieselben Migrationen wie im echten Betrieb

        await IdentitySeeder.EnsureRolesAsync(services.GetRequiredService<RoleManager<IdentityRole>>());
        var users = services.GetRequiredService<UserManager<AppUser>>();
        await IdentitySeeder.EnsureUserAsync(users, TestUsers.Admin, Password, Roles.Admin);
        await IdentitySeeder.EnsureUserAsync(users, TestUsers.LabManager, Password, Roles.LabManager);
        await IdentitySeeder.EnsureUserAsync(users, TestUsers.Employee, Password, Roles.Employee);
        await IdentitySeeder.EnsureUserAsync(users, TestUsers.Colleague, Password, Roles.Employee);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Eigene Umgebung "Testing": Program.cs legt dann KEINE Beispieldaten an.
        builder.UseEnvironment("Testing");

        // Die echte Uhr durch unsere feste Uhr ersetzen.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    // IAsyncLifetime verlangt DisposeAsync mit Rückgabetyp Task.
    // WebApplicationFactory hat schon eins mit ValueTask. Darum diese ausdrückliche Variante.
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

/// <summary>E-Mail-Adressen der Testbenutzer.</summary>
public static class TestUsers
{
    public const string Admin = "admin@test.local";
    public const string LabManager = "labor@test.local";
    public const string Employee = "mitarbeiter@test.local";
    public const string Colleague = "kollegin@test.local";
}

/// <summary>
/// Alle Testklassen mit [Collection("api")] teilen sich EINE gestartete API und EINE Datenbank.
/// Das spart Zeit, weil PostgreSQL nur einmal startet.
/// Tests in derselben Collection laufen nacheinander, nicht gleichzeitig.
/// </summary>
[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<CalTrackApiFactory>
{
}
