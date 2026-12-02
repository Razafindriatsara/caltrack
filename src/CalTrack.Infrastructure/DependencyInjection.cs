using CalTrack.Application.Abstractions;
using CalTrack.Infrastructure.Persistence;
using CalTrack.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CalTrack.Infrastructure;

/// <summary>
/// Meldet Datenbank und Repositories beim DI-Container an.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Die Verbindungsdaten stehen in appsettings.Development.json
        // oder später in einer Umgebungsvariable (ConnectionStrings__CalTrack).
        var connectionString = configuration.GetConnectionString("CalTrack")
            ?? throw new InvalidOperationException(
                "Connection String 'CalTrack' fehlt. Siehe appsettings.Development.json.");

        services.AddDbContext<CalTrackDbContext>(options => options.UseNpgsql(connectionString));

        // Wenn jemand IUnitOfWork verlangt, bekommt er denselben DbContext dieser Anfrage.
        // So speichert SaveChanges genau die Änderungen, die die Repositories vorgemerkt haben.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CalTrackDbContext>());

        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IDeviceTypeRepository, DeviceTypeRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();

        return services;
    }
}
