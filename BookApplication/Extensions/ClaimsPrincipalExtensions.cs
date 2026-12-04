using System.Security.Claims;

namespace BookApplication.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal user)
    => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public static bool IsLibrarian(this ClaimsPrincipal user)
            => user.IsInRole("LIBRARIAN");
    }
}
