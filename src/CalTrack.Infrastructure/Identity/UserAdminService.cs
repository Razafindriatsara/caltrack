using CalTrack.Application.Common;
using CalTrack.Application.Security;
using CalTrack.Application.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CalTrack.Infrastructure.Identity;

/// <summary>
/// Benutzerverwaltung mit ASP.NET Core Identity.
/// UserManager ist die offizielle Klasse von Identity für alles rund um Benutzer.
/// </summary>
internal sealed class UserAdminService(UserManager<AppUser> userManager) : IUserAdminService
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct = default)
    {
        var users = await userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync(ct);

        // Für jeden Benutzer die Rolle nachschlagen.
        // Bei vielen Benutzern wäre ein JOIN schneller. Für ein Labor reicht das.
        var result = new List<UserDto>();
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            result.Add(new UserDto(user.Id, user.Email ?? "", roles.FirstOrDefault()));
        }

        return result;
    }

    public async Task<UserDto> SetRoleAsync(string userId, string role, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("Benutzer", userId);

        // Alte Rollen entfernen, neue setzen. So hat jeder Benutzer genau eine Rolle.
        var oldRoles = await userManager.GetRolesAsync(user);
        await EnsureSuccess(userManager.RemoveFromRolesAsync(user, oldRoles));
        await EnsureSuccess(userManager.AddToRoleAsync(user, role));

        return new UserDto(user.Id, user.Email ?? "", role);
    }

    // Identity meldet Fehler nicht als Exception, sondern als IdentityResult.
    // Diese Hilfsmethode macht daraus eine Exception, damit der Fehler nicht untergeht.
    private static async Task EnsureSuccess(Task<IdentityResult> operation)
    {
        var result = await operation;
        if (!result.Succeeded)
        {
            throw new ConflictException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}

/// <summary>
/// Legt die drei Rollen an und, wenn gewünscht, Testbenutzer.
/// Läuft beim Start in der Entwicklung und in den Integrationstests.
/// </summary>
public static class IdentitySeeder
{
    /// <summary>Legt fehlende Rollen an. Kann bei jedem Start laufen.</summary>
    public static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    /// <summary>
    /// Legt einen Benutzer mit Rolle an, falls es die E-Mail noch nicht gibt.
    /// </summary>
    public static async Task EnsureUserAsync(UserManager<AppUser> userManager, string email, string password, string role)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                $"Benutzer {email} konnte nicht angelegt werden: " +
                string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(user, role);
    }
}
