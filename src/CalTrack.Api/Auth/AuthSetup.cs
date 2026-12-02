using CalTrack.Application.Abstractions;
using CalTrack.Application.Security;
using CalTrack.Infrastructure.Identity;
using CalTrack.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace CalTrack.Api.Auth;

/// <summary>
/// Alles rund um Anmeldung (Authentifizierung: "Wer bist du?")
/// und Berechtigung (Autorisierung: "Was darfst du?").
/// </summary>
internal static class AuthSetup
{
    public static IServiceCollection AddCalTrackAuth(this IServiceCollection services)
    {
        // ASP.NET Core Identity mit fertigen API-Endpunkten (/login, /register, ...).
        // Nach dem Login bekommt man ein Token. Das schickt man bei jeder Anfrage im Header mit:
        //   Authorization: Bearer <token>
        services.AddIdentityApiEndpoints<AppUser>(options =>
            {
                // Passwortregeln: mindestens 10 Zeichen mit Groß-, Kleinbuchstabe, Ziffer und Sonderzeichen.
                options.Password.RequiredLength = 10;

                // Nach 5 falschen Passwörtern ist das Konto 5 Minuten gesperrt. Schützt vor Raten.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()                       // Rollen einschalten
            .AddEntityFrameworkStores<CalTrackDbContext>();  // Benutzer in unserer Datenbank speichern

        // Die drei Berechtigungsregeln. Die Namen stehen in Application/Security/Roles.cs.
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.Staff, p => p.RequireRole(Roles.Employee, Roles.LabManager, Roles.Admin))
            .AddPolicy(Policies.LabManagement, p => p.RequireRole(Roles.LabManager, Roles.Admin))
            .AddPolicy(Policies.AdminOnly, p => p.RequireRole(Roles.Admin));

        // ICurrentUser liest den Benutzer aus der laufenden HTTP-Anfrage.
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        return services;
    }
}
