using CalTrack.Application.Abstractions;
using CalTrack.Application.Common;
using CalTrack.Application.Security;
using CalTrack.Domain.Devices;

namespace CalTrack.Application.Loans;

/// <summary>
/// Anwendungsfälle rund um die Ausleihe.
/// Die Regeln (Kalibrierung gültig? Gerät frei?) stehen in Device.Lend.
/// Hier kommt nur dazu, WER etwas tun darf.
/// </summary>
public sealed class LoanService(
    IDeviceRepository devices,
    ILoanRepository loans,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
{
    /// <summary>Der angemeldete Benutzer leiht ein Gerät aus.</summary>
    public async Task<LoanDto> LendAsync(Guid deviceId, LendDeviceRequest request, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(deviceId, ct);
        var today = clock.Today();

        // Die Domain prüft alle Regeln und wirft einen Fehler, wenn etwas nicht passt.
        var loan = device.Lend(currentUser.UserId, today, request.PlannedReturnOn);

        await unitOfWork.SaveChangesAsync(ct);
        return LoanDto.From(loan, today);
    }

    /// <summary>
    /// Gibt ein Gerät zurück.
    /// Erlaubt für die Person, die es ausgeliehen hat, und für Laborleitung oder Admin.
    /// </summary>
    public async Task<LoanDto> ReturnAsync(Guid deviceId, CancellationToken ct = default)
    {
        var device = await LoadDeviceAsync(deviceId, ct);
        var today = clock.Today();

        // Erst prüfen, ob es überhaupt eine offene Ausleihe gibt.
        // Ohne Ausleihe wirft device.Return weiter unten den passenden Fehler.
        var openLoan = device.OpenLoan;
        if (openLoan is not null && !MayReturn(openLoan.UserId))
        {
            throw new ForbiddenException("Nur die ausleihende Person oder die Laborleitung kann das Gerät zurückgeben.");
        }

        device.Return(today);
        await unitOfWork.SaveChangesAsync(ct);

        // Nach der Rückgabe ist openLoan abgeschlossen (ReturnedOn ist gesetzt).
        return LoanDto.From(openLoan!, today);
    }

    /// <summary>Alle Ausleihen mit Filtern. Nur für Laborleitung und Admin (siehe Endpunkt).</summary>
    public Task<PagedResult<LoanListItem>> SearchAsync(LoanFilter filter, PageRequest page, CancellationToken ct = default) =>
        loans.SearchAsync(filter, clock.Today(), page, ct);

    /// <summary>Nur die eigenen Ausleihen des angemeldeten Benutzers.</summary>
    public Task<PagedResult<LoanListItem>> MineAsync(bool openOnly, PageRequest page, CancellationToken ct = default) =>
        loans.SearchAsync(new LoanFilter(OpenOnly: openOnly, UserId: currentUser.UserId), clock.Today(), page, ct);

    // Darf der aktuelle Benutzer eine Ausleihe von "borrowerId" zurückgeben?
    private bool MayReturn(string borrowerId) =>
        borrowerId == currentUser.UserId
        || currentUser.IsInRole(Roles.LabManager)
        || currentUser.IsInRole(Roles.Admin);

    private async Task<Device> LoadDeviceAsync(Guid id, CancellationToken ct) =>
        await devices.GetByIdAsync(id, ct) ?? throw new NotFoundException("Gerät", id);
}
