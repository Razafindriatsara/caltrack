namespace CalTrack.Application.Security;

/// <summary>
/// Die drei Rollen aus dem Lastenheft.
/// Die Namen sind Englisch, weil sie im Code und in den Tokens stehen.
/// </summary>
public static class Roles
{
    /// <summary>Admin: darf alles, auch Benutzern Rollen geben.</summary>
    public const string Admin = "Admin";

    /// <summary>Laborleitung: Geräte und Kalibrierungen pflegen, alle Ausleihen sehen.</summary>
    public const string LabManager = "LabManager";

    /// <summary>Mitarbeitende: Geräte suchen, ausleihen und zurückgeben.</summary>
    public const string Employee = "Employee";

    /// <summary>Alle Rollen, zum Beispiel zum Anlegen beim Start.</summary>
    public static readonly IReadOnlyList<string> All = [Admin, LabManager, Employee];
}

/// <summary>
/// Namen der Berechtigungsregeln (Policies).
/// Eine Policy sagt: "Wer darf das?". Die Endpunkte verweisen nur auf den Namen.
/// Festgelegt werden die Regeln in der API (Program.cs).
/// </summary>
public static class Policies
{
    /// <summary>Jede Person mit einer der drei Rollen.</summary>
    public const string Staff = "Staff";

    /// <summary>Laborleitung oder Admin.</summary>
    public const string LabManagement = "LabManagement";

    /// <summary>Nur Admin.</summary>
    public const string AdminOnly = "AdminOnly";
}
