using CalTrack.Api.Validation;
using CalTrack.Application.Common;
using CalTrack.Application.Devices;
using CalTrack.Application.Security;
using CalTrack.Domain.Devices;

namespace CalTrack.Api.Endpoints;

/// <summary>
/// Endpunkte für Geräte und Kalibrierungen unter /api/devices.
/// </summary>
internal static class DeviceEndpoints
{
    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        // Lesen dürfen alle mit einer Rolle. Ändern nur Laborleitung und Admin (siehe unten).
        var group = app.MapGroup("/api/devices")
            .WithTags("Geräte")
            .RequireAuthorization(Policies.Staff);

        // GET /api/devices?search=osz&status=Available&page=1&pageSize=20
        // [AsParameters] liest alle Eigenschaften von DeviceQuery aus der Adresse (Query-String).
        group.MapGet("/", ([AsParameters] DeviceQuery query, DeviceService service, CancellationToken ct) =>
                service.SearchAsync(
                    new DeviceFilter(query.DeviceTypeId, query.LocationId, query.Status, query.Search),
                    new PageRequest(query.Page ?? 1, query.PageSize ?? 20),
                    ct))
            .WithSummary("Geräte suchen und filtern");

        // GET /api/devices/{id} -> Details mit Kalibrierprotokoll
        group.MapGet("/{id:guid}", (Guid id, DeviceService service, CancellationToken ct) =>
                service.GetAsync(id, ct))
            .WithSummary("Gerätedetails")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST /api/devices -> neues Gerät
        group.MapPost("/", async (CreateDeviceRequest request, DeviceService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(request, ct);
                return Results.Created($"/api/devices/{created.Id}", created);
            })
            .WithSummary("Gerät anlegen")
            .RequireAuthorization(Policies.LabManagement)
            .WithValidation<CreateDeviceRequest>()
            .Produces<DeviceDetails>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // PUT /api/devices/{id}/location -> Standort ändern
        group.MapPut("/{id:guid}/location",
                (Guid id, MoveDeviceRequest request, DeviceService service, CancellationToken ct) =>
                    service.MoveAsync(id, request, ct))
            .WithSummary("Standort ändern")
            .RequireAuthorization(Policies.LabManagement)
            .WithValidation<MoveDeviceRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST /api/devices/{id}/retire -> ausmustern
        // POST statt DELETE, weil das Gerät nicht gelöscht wird. Es bekommt nur einen neuen Status.
        group.MapPost("/{id:guid}/retire", (Guid id, DeviceService service, CancellationToken ct) =>
                service.RetireAsync(id, ct))
            .WithSummary("Gerät ausmustern")
            .RequireAuthorization(Policies.LabManagement)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // GET /api/devices/{id}/availability -> darf es heute ausgeliehen werden?
        group.MapGet("/{id:guid}/availability", (Guid id, DeviceService service, CancellationToken ct) =>
                service.GetAvailabilityAsync(id, ct))
            .WithSummary("Ausleihbarkeit prüfen")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // --- Kalibrierungen ------------------------------------------------

        // GET /api/devices/{id}/calibrations -> Protokoll, neueste zuerst
        group.MapGet("/{id:guid}/calibrations", (Guid id, DeviceService service, CancellationToken ct) =>
                service.GetCalibrationsAsync(id, ct))
            .WithTags("Kalibrierungen")
            .WithSummary("Kalibrierprotokoll");

        // POST /api/devices/{id}/calibrations -> neue Kalibrierung
        group.MapPost("/{id:guid}/calibrations",
                async (Guid id, RecordCalibrationRequest request, DeviceService service, CancellationToken ct) =>
                {
                    var created = await service.RecordCalibrationAsync(id, request, ct);
                    return Results.Created($"/api/devices/{id}/calibrations/{created.Id}", created);
                })
            .WithTags("Kalibrierungen")
            .WithSummary("Kalibrierung eintragen")
            .RequireAuthorization(Policies.LabManagement)
            .WithValidation<RecordCalibrationRequest>()
            .Produces<CalibrationDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    /// <summary>
    /// Mögliche Filter in der Adresse. Alles optional.
    /// Beispiel: /api/devices?status=Available&amp;search=multi
    /// </summary>
    internal sealed record DeviceQuery(
        Guid? DeviceTypeId,
        Guid? LocationId,
        DeviceStatus? Status,
        string? Search,
        int? Page,
        int? PageSize);
}
