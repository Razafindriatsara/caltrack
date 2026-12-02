using CalTrack.Domain.Devices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CalTrack.Infrastructure.Persistence.Configurations;

/// <summary>
/// Beschreibt die Tabelle "devices".
/// Wir legen alles hier fest und nicht mit Attributen in der Domain-Klasse.
/// So bleibt die Domain frei von Datenbank-Details.
/// </summary>
internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(d => d.Id);

        // Textspalten mit Höchstlänge. Ohne Angabe wäre es "text" ohne Grenze.
        builder.Property(d => d.InventoryNumber).HasMaxLength(50).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Manufacturer).HasMaxLength(100).IsRequired();
        builder.Property(d => d.SerialNumber).HasMaxLength(100).IsRequired();

        // Den Status als Text speichern ("Available") statt als Zahl (0).
        // So ist die Tabelle auch ohne Code lesbar.
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);

        // Inventarnummer ist eindeutig. Die Datenbank verhindert doppelte Werte.
        builder.HasIndex(d => d.InventoryNumber).IsUnique();

        // Beziehung: Viele Geräte gehören zu einer Geräteart.
        // Restrict: Eine Geräteart mit Geräten darf nicht gelöscht werden.
        builder.HasOne(d => d.DeviceType)
            .WithMany()
            .HasForeignKey(d => d.DeviceTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Beziehung: Viele Geräte stehen an einem Standort.
        // Die Domain kennt nur die LocationId, keine Navigation. Darum HasOne<Location>() ohne Lambda.
        builder.HasOne<Location>()
            .WithMany()
            .HasForeignKey(d => d.LocationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Beziehung: Ein Gerät hat viele Kalibrierungen und Ausleihen.
        // Cascade: Wird ein Gerät gelöscht, verschwinden auch seine Einträge.
        builder.HasMany(d => d.Calibrations)
            .WithOne()
            .HasForeignKey(c => c.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.Loans)
            .WithOne()
            .HasForeignKey(l => l.DeviceId)
            .OnDelete(DeleteBehavior.Cascade);

        // Die Listen sind in der Domain private Felder (_calibrations, _loans).
        // EF Core soll direkt diese Felder füllen, nicht die schreibgeschützten Eigenschaften.
        builder.Navigation(d => d.Calibrations).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(d => d.Loans).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Berechnete Eigenschaften gehören nicht in die Tabelle.
        builder.Ignore(d => d.LatestCalibration);
        builder.Ignore(d => d.NextCalibrationDueOn);
        builder.Ignore(d => d.OpenLoan);
    }
}
