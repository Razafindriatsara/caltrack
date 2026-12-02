namespace CalTrack.Application.Abstractions;

/// <summary>
/// Wer schickt gerade die Anfrage?
///
/// Die Anwendungsschicht kennt kein HTTP. Darum fragt sie über diese Schnittstelle nach dem Benutzer.
/// Die API setzt sie um, indem sie den Benutzer aus dem Anmelde-Token liest.
/// In Tests kann man einfach einen festen Benutzer einsetzen.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Id des angemeldeten Benutzers. Wirft einen Fehler, wenn niemand angemeldet ist.</summary>
    string UserId { get; }

    /// <summary>Hat der Benutzer diese Rolle?</summary>
    bool IsInRole(string role);
}
