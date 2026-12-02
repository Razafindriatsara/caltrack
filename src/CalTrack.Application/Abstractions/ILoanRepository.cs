using CalTrack.Application.Common;
using CalTrack.Application.Loans;

namespace CalTrack.Application.Abstractions;

/// <summary>
/// Lesezugriff auf Ausleihen für Listen.
/// Ausleihen anlegen und abschließen geht nur über das Gerät (Device.Lend, Device.Return),
/// darum gibt es hier keine Methode zum Schreiben.
/// </summary>
public interface ILoanRepository
{
    /// <summary>
    /// Sucht Ausleihen, neueste zuerst.
    /// </summary>
    /// <param name="today">Heutiges Datum, um "überfällig" zu bestimmen.</param>
    Task<PagedResult<LoanListItem>> SearchAsync(
        LoanFilter filter,
        DateOnly today,
        PageRequest page,
        CancellationToken cancellationToken = default);
}
