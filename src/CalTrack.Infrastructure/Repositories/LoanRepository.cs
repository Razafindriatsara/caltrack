using CalTrack.Application.Abstractions;
using CalTrack.Application.Common;
using CalTrack.Application.Loans;
using CalTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CalTrack.Infrastructure.Repositories;

/// <summary>
/// Ausleihlisten mit EF Core.
/// </summary>
internal sealed class LoanRepository(CalTrackDbContext db) : ILoanRepository
{
    public async Task<PagedResult<LoanListItem>> SearchAsync(
        LoanFilter filter,
        DateOnly today,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        // Ausleihe + Gerät + Benutzer zusammenführen.
        // Diese Schreibweise ("query syntax") sieht aus wie SQL und ist bei JOINs gut lesbar.
        // Beim Benutzer ein LEFT JOIN (DefaultIfEmpty): Die Ausleihe bleibt sichtbar,
        // auch wenn der Benutzer inzwischen gelöscht wurde.
        var query =
            from loan in db.Loans.AsNoTracking()
            join device in db.Devices on loan.DeviceId equals device.Id
            join user in db.Users on loan.UserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            select new { loan, device, user };

        if (filter.OpenOnly || filter.OverdueOnly)
        {
            query = query.Where(x => x.loan.ReturnedOn == null);
        }

        if (filter.OverdueOnly)
        {
            // Überfällig = noch offen UND geplantes Rückgabedatum liegt vor heute.
            query = query.Where(x => x.loan.PlannedReturnOn < today);
        }

        if (filter.UserId is { } userId)
        {
            query = query.Where(x => x.loan.UserId == userId);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.loan.LoanedOn)
            .ThenBy(x => x.device.InventoryNumber)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(x => new LoanListItem(
                x.loan.Id,
                x.device.Id,
                x.device.InventoryNumber,
                x.device.Name,
                x.loan.UserId,
                x.user == null ? null : x.user.Email,
                x.loan.LoanedOn,
                x.loan.PlannedReturnOn,
                x.loan.ReturnedOn,
                x.loan.ReturnedOn == null && x.loan.PlannedReturnOn < today))
            .ToListAsync(cancellationToken);

        return new PagedResult<LoanListItem>(items, page.SafePage, page.SafePageSize, total);
    }
}
