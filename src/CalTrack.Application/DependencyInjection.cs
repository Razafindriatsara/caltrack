using CalTrack.Application.Devices;
using CalTrack.Application.DeviceTypes;
using CalTrack.Application.Loans;
using CalTrack.Application.Locations;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CalTrack.Application;

/// <summary>
/// Meldet alle Services der Anwendungsschicht beim DI-Container an.
/// Program.cs ruft nur builder.Services.AddApplication() auf und muss die Einzelteile nicht kennen.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // "Scoped" heißt: ein neues Objekt pro HTTP-Anfrage.
        // Passt zum DbContext, der ebenfalls pro Anfrage neu erzeugt wird.
        services.AddScoped<DeviceTypeService>();
        services.AddScoped<LocationService>();
        services.AddScoped<DeviceService>();
        services.AddScoped<LoanService>();

        // Findet alle Validatoren in diesem Projekt automatisch und meldet sie an.
        // Ein neuer Validator muss also nirgends extra eingetragen werden.
        services.AddValidatorsFromAssemblyContaining<LoanService>();

        return services;
    }
}
