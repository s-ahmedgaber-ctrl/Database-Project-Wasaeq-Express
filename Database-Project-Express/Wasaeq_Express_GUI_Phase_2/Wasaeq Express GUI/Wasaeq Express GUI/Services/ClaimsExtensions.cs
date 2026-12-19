using System.Security.Claims;

namespace Wasaeq_Express_GUI.Services;

/// <summary>
/// Auth contract for the whole team:
///   User.GetUserId()  -> user_id of the signed-in account (from the auth cookie)
///   User.GetRole()    -> "Client" | "Courier" | "Admin"
/// Never trust a user id that comes from a form or query string.
/// </summary>
public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string GetRole(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role) ?? "";
}
