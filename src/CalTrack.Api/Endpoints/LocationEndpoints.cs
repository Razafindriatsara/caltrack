using CalTrack.Api.Validation;
using CalTrack.Application.Locations;
using CalTrack.Application.Security;

namespace CalTrack.Api.Endpoints;

/// <summary>
/// Endpunkte für Standorte unter /api/locations.
/// </summary>
internal static class LocationEndpoints
{
    public static IEndpointRouteBuilder MapLocationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/locations")
            .WithTags("Standorte")
            .RequireAuthorization(Policies.Staff);

        // GET /api/locations -> alle Standorte
        group.MapGet("/", (LocationService service, CancellationToken ct) =>
                service.ListAsync(ct))
            .WithSummary("Alle Standorte");

        // POST /api/locations -> neuer Standort
        group.MapPost("/", async (CreateLocationRequest request, LocationService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(request, ct);
                return Results.Created($"/api/locations/{created.Id}", created);
            })
            .WithSummary("Standort anlegen")
            .RequireAuthorization(Policies.LabManagement)
            .WithValidation<CreateLocationRequest>()
            .Produces<LocationDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
