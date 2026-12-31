using System.Security.Claims;

namespace PlantCare.Shared.Web;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The id of the signed-in user. Only call this where authentication is required.</summary>
    public static long GetUserId(this ClaimsPrincipal user) =>
        long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedAccessException("The access token has no user id.");
}
