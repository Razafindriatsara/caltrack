using Microsoft.AspNetCore.Identity;

namespace CalTrack.Infrastructure.Identity;

/// <summary>
/// Ein Benutzer von CalTrack.
///
/// IdentityUser bringt schon alles Nötige mit: Id, E-Mail, Passwort-Hash, Sperre nach Fehlversuchen.
/// Wir erben davon und können später eigene Felder ergänzen, zum Beispiel den Anzeigenamen.
/// </summary>
public sealed class AppUser : IdentityUser
{
}
