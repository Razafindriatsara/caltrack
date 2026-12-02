using System.Security.Claims;
using CalTrack.Application.Abstractions;

namespace CalTrack.Api.Auth;

/// <summary>
/// Liest den angemeldeten Benutzer aus der HTTP-Anfrage.
///
/// Nach dem Login steckt im Token eine Liste von "Claims" (Angaben über den Benutzer):
/// seine Id, seine E-Mail, seine Rollen. ASP.NET Core packt sie in HttpContext.User.
/// </summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal User =>
        accessor.HttpContext?.User ?? throw new InvalidOperationException("Keine laufende HTTP-Anfrage.");

    // ClaimTypes.NameIdentifier ist die Benutzer-Id von Identity.
    public string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Niemand ist angemeldet.");

    public bool IsInRole(string role) => User.IsInRole(role);
}
