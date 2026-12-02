namespace CalTrack.Application.Common;

/// <summary>
/// Eine Seite aus einer langen Liste.
/// Statt 10.000 Geräte auf einmal zu schicken, liefert die API zum Beispiel 20 pro Seite.
/// </summary>
/// <typeparam name="T">Art der Einträge, zum Beispiel DeviceListItem.</typeparam>
/// <param name="Items">Die Einträge dieser Seite.</param>
/// <param name="Page">Seitennummer, beginnt bei 1.</param>
/// <param name="PageSize">Einträge pro Seite.</param>
/// <param name="TotalCount">Wie viele Einträge es insgesamt gibt (über alle Seiten).</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>Anzahl der Seiten. Beispiel: 45 Einträge, 20 pro Seite = 3 Seiten.</summary>
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>
/// Angaben zur gewünschten Seite. Ungültige Werte werden korrigiert statt abgelehnt.
/// </summary>
public sealed record PageRequest(int Page = 1, int PageSize = 20)
{
    public const int MaxPageSize = 100;

    /// <summary>Seite mindestens 1.</summary>
    public int SafePage => Math.Max(1, Page);

    /// <summary>Seitengröße zwischen 1 und 100.</summary>
    public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);

    /// <summary>Wie viele Einträge übersprungen werden. Seite 3 bei 20 pro Seite: 40.</summary>
    public int Skip => (SafePage - 1) * SafePageSize;
}
