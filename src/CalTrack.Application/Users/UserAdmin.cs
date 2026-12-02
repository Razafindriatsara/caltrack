namespace CalTrack.Application.Users;

/// <summary>Antwort: ein Benutzer mit seiner Rolle.</summary>
public sealed record UserDto(string Id, string Email, string? Role);

/// <summary>Anfrage: Rolle eines Benutzers setzen.</summary>
public sealed record ChangeRoleRequest(string Role);

/// <summary>
/// Benutzerverwaltung für Admins.
/// Die Umsetzung steht in Infrastructure, weil sie ASP.NET Core Identity braucht.
///
/// Vereinfachung: Jeder Benutzer hat höchstens EINE Rolle.
/// Neu registrierte Benutzer haben noch keine Rolle und dürfen nichts, bis ein Admin sie freischaltet.
/// </summary>
public interface IUserAdminService
{
    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct = default);

    /// <summary>Setzt die Rolle und entfernt alle anderen.</summary>
    Task<UserDto> SetRoleAsync(string userId, string role, CancellationToken ct = default);
}
