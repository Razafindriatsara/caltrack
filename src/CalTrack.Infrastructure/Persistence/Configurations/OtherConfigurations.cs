using CalTrack.Domain.Calibrations;
using CalTrack.Domain.Devices;
using CalTrack.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CalTrack.Infrastructure.Persistence.Configurations;

/// <summary>Tabelle "device_types".</summary>
internal sealed class DeviceTypeConfiguration : IEntityTypeConfiguration<DeviceType>
{
    public void Configure(EntityTypeBuilder<DeviceType> builder)
    {
        builder.ToTable("device_types");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(t => t.Name).IsUnique();
    }
}

/// <summary>Tabelle "locations".</summary>
internal sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("locations");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Building).HasMaxLength(50).IsRequired();
        builder.Property(l => l.Room).HasMaxLength(50).IsRequired();

        // Gebäude und Raum zusammen sind eindeutig.
        builder.HasIndex(l => new { l.Building, l.Room }).IsUnique();
    }
}

/// <summary>Tabelle "calibration_records".</summary>
internal sealed class CalibrationRecordConfiguration : IEntityTypeConfiguration<CalibrationRecord>
{
    public void Configure(EntityTypeBuilder<CalibrationRecord> builder)
    {
        builder.ToTable("calibration_records");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Inspector).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Result).HasConversion<string>().HasMaxLength(20);

        // Index für schnelle Abfragen "Was wird bald fällig?" (Dashboard, Etappe 3).
        builder.HasIndex(c => new { c.DeviceId, c.CalibratedOn });
        builder.HasIndex(c => c.NextDueOn);
    }
}

/// <summary>Tabelle "loans".</summary>
internal sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("loans");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.UserId).HasMaxLength(450).IsRequired();

        // IsOpen wird aus ReturnedOn berechnet und nicht gespeichert.
        builder.Ignore(l => l.IsOpen);

        // Pro Gerät höchstens EINE offene Ausleihe. Die Datenbank sichert das zusätzlich ab:
        // Eindeutiger Index auf DeviceId, aber nur für Zeilen ohne Rückgabedatum.
        builder.HasIndex(l => l.DeviceId)
            .IsUnique()
            .HasFilter("\"ReturnedOn\" IS NULL")
            .HasDatabaseName("IX_loans_one_open_loan_per_device");
    }
}
