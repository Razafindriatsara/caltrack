using CalTrack.Application.Abstractions;
using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Common;
using CalTrack.Domain.Devices;
using CalTrack.Domain.Loans;
using CalTrack.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CalTrack.Infrastructure.Persistence;

/// <summary>
/// Der DbContext ist die Verbindung zwischen unseren Klassen und der Datenbank.
/// Jede DbSet-Eigenschaft steht für eine Tabelle.
///
/// Er erbt von IdentityDbContext. Damit kommen die Tabellen für Benutzer und Rollen
/// (AspNetUsers, AspNetRoles, ...) automatisch dazu.
///
/// Er erfüllt auch IUnitOfWork: SaveChangesAsync schreibt alle Änderungen
/// in einer einzigen Transaktion in die Datenbank.
/// </summary>
public sealed class CalTrackDbContext(DbContextOptions<CalTrackDbContext> options)
    : IdentityDbContext<AppUser>(options), IUnitOfWork
{
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceType> DeviceTypes => Set<DeviceType>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<CalibrationRecord> CalibrationRecords => Set<CalibrationRecord>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Zuerst die Identity-Tabellen konfigurieren lassen. Muss als Erstes stehen.
        base.OnModelCreating(modelBuilder);

        // Lädt alle Konfigurationsklassen aus dem Ordner "Configurations" automatisch.
        // Jede Klasse beschreibt eine Tabelle (Spalten, Längen, Indizes, Beziehungen).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CalTrackDbContext).Assembly);

        // Regel für alle Entitäten: Die Id erzeugt unser Code (Guid.NewGuid()), nicht die Datenbank.
        // Wichtig: Sonst hält EF Core neue Kalibrierungen für schon gespeichert
        // und versucht ein UPDATE statt eines INSERT.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(Entity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(Entity.Id))
                    .ValueGeneratedNever();
            }
        }
    }

    // SaveChangesAsync gibt es schon in DbContext. Diese Zeile erfüllt die Schnittstelle IUnitOfWork,
    // die nur "Task" ohne Rückgabewert erwartet.
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        await SaveChangesAsync(cancellationToken);
}
