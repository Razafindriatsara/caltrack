using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CalTrack.Infrastructure.Persistence;

/// <summary>
/// Wird nur vom Werkzeug "dotnet ef" benutzt, zum Beispiel beim Anlegen einer Migration.
/// Das Werkzeug braucht einen DbContext, ohne die ganze Web-API zu starten.
/// Die Werte passen zur docker-compose.yml. Mit der echten App hat diese Klasse nichts zu tun.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CalTrackDbContext>
{
    public CalTrackDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CalTrackDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=caltrack;Username=caltrack;Password=caltrack_dev")
            .Options;

        return new CalTrackDbContext(options);
    }
}
