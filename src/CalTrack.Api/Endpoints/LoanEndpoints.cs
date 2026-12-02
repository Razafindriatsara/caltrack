using CalTrack.Api.Validation;
using CalTrack.Application.Common;
using CalTrack.Application.Loans;
using CalTrack.Application.Security;

namespace CalTrack.Api.Endpoints;

/// <summary>
/// Endpunkte für Ausleihe und Rückgabe.
/// </summary>
internal static class LoanEndpoints
{
    public static IEndpointRouteBuilder MapLoanEndpoints(this IEndpointRouteBuilder app)
    {
        // --- Am Gerät: ausleihen und zurückgeben ---------------------------
        var device = app.MapGroup("/api/devices/{id:guid}")
            .WithTags("Ausleihe")
            .RequireAuthorization(Policies.Staff);

        // POST /api/devices/{id}/loan -> der angemeldete Benutzer leiht das Gerät aus
        device.MapPost("/loan", async (Guid id, LendDeviceRequest request, LoanService service, CancellationToken ct) =>
            {
                var loan = await service.LendAsync(id, request, ct);
                return Results.Created($"/api/loans/{loan.Id}", loan);
            })
            .WithSummary("Gerät ausleihen")
            .WithValidation<LendDeviceRequest>()
            .Produces<LoanDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // POST /api/devices/{id}/return -> Gerät zurückgeben
        device.MapPost("/return", (Guid id, LoanService service, CancellationToken ct) =>
                service.ReturnAsync(id, ct))
            .WithSummary("Gerät zurückgeben")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // --- Listen ---------------------------------------------------------
        var loans = app.MapGroup("/api/loans").WithTags("Ausleihe");

        // GET /api/loans?openOnly=true&overdueOnly=true -> alle Ausleihen (Laborleitung)
        loans.MapGet("/", (bool? openOnly, bool? overdueOnly, int? page, int? pageSize, LoanService service, CancellationToken ct) =>
                service.SearchAsync(
                    new LoanFilter(openOnly ?? false, overdueOnly ?? false),
                    new PageRequest(page ?? 1, pageSize ?? 20),
                    ct))
            .WithSummary("Alle Ausleihen, filterbar nach offen und überfällig")
            .RequireAuthorization(Policies.LabManagement);

        // GET /api/loans/mine -> nur meine Ausleihen
        loans.MapGet("/mine", (bool? openOnly, int? page, int? pageSize, LoanService service, CancellationToken ct) =>
                service.MineAsync(openOnly ?? false, new PageRequest(page ?? 1, pageSize ?? 20), ct))
            .WithSummary("Meine Ausleihen")
            .RequireAuthorization(Policies.Staff);

        return app;
    }
}
