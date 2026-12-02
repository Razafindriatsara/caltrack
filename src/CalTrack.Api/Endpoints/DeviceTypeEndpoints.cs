using CalTrack.Api.Validation;
using CalTrack.Application.DeviceTypes;
using CalTrack.Application.Security;

namespace CalTrack.Api.Endpoints;

/// <summary>
/// Endpunkte für Gerätearten unter /api/device-types.
///
/// Wir benutzen "Minimal APIs": ein Endpunkt ist eine Zeile mit Adresse und Funktion.
/// Die Parameter (Service, Anfrage, Id) füllt ASP.NET Core automatisch.
/// </summary>
internal static class DeviceTypeEndpoints
{
    public static IEndpointRouteBuilder MapDeviceTypeEndpoints(this IEndpointRouteBuilder app)
    {
        // Eine Gruppe: alle Adressen beginnen mit /api/device-types.
        // WithTags sortiert die Endpunkte in der API-Doku unter "Gerätearten".
        // RequireAuthorization: Nur angemeldete Personen mit einer Rolle kommen hier hinein.
        var group = app.MapGroup("/api/device-types")
            .WithTags("Gerätearten")
            .RequireAuthorization(Policies.Staff);

        // GET /api/device-types  -> alle Gerätearten
        group.MapGet("/", (DeviceTypeService service, CancellationToken ct) =>
                service.ListAsync(ct))
            .WithSummary("Alle Gerätearten");

        // POST /api/device-types -> neue Geräteart
        // Antwort 201 Created mit der Adresse des neuen Eintrags.
        group.MapPost("/", async (CreateDeviceTypeRequest request, DeviceTypeService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(request, ct);
                return Results.Created($"/api/device-types/{created.Id}", created);
            })
            .WithSummary("Geräteart anlegen")
            .RequireAuthorization(Policies.LabManagement)   // zusätzlich: nur Laborleitung und Admin
            .WithValidation<CreateDeviceTypeRequest>()
            .Produces<DeviceTypeDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // PUT /api/device-types/{id}/interval -> Kalibrierintervall ändern
        // "{id:guid}" heißt: Nur gültige Guids passen auf diese Adresse.
        group.MapPut("/{id:guid}/interval",
                (Guid id, ChangeIntervalRequest request, DeviceTypeService service, CancellationToken ct) =>
                    service.ChangeIntervalAsync(id, request, ct))
            .WithSummary("Kalibrierintervall ändern")
            .RequireAuthorization(Policies.LabManagement)
            .WithValidation<ChangeIntervalRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
