using CalTrack.Api.Validation;
using CalTrack.Application.Security;
using CalTrack.Application.Users;

namespace CalTrack.Api.Endpoints;

/// <summary>
/// Benutzerverwaltung unter /api/users. Nur für Admins.
/// Anmelden und Registrieren laufen über /api/auth (fertige Endpunkte von Identity).
/// </summary>
internal static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
            .WithTags("Benutzer")
            .RequireAuthorization(Policies.AdminOnly);

        // GET /api/users -> alle Benutzer mit Rolle
        group.MapGet("/", (IUserAdminService service, CancellationToken ct) => service.ListAsync(ct))
            .WithSummary("Alle Benutzer");

        // PUT /api/users/{id}/role -> Rolle setzen, zum Beispiel neue Mitarbeitende freischalten
        // Hier kein ":guid", weil Identity die Id als Text speichert.
        group.MapPut("/{id}/role", (string id, ChangeRoleRequest request, IUserAdminService service, CancellationToken ct) =>
                service.SetRoleAsync(id, request.Role, ct))
            .WithSummary("Rolle setzen (Admin, LabManager oder Employee)")
            .WithValidation<ChangeRoleRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
