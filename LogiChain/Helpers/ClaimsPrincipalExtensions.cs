using System.Security.Claims;

namespace LogiChain.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        public const string CompanyIdClaim = "logichain:company_id";
        public const string FullNameClaim = "logichain:full_name";

        public static string? GetUserId(this ClaimsPrincipal user) =>
            user.FindFirstValue(ClaimTypes.NameIdentifier);

        // Company scope of the signed-in user. Admins are never scoped.
        public static int? GetCompanyScope(this ClaimsPrincipal user)
        {
            if (user.IsInRole(Roles.Admin)) return null;
            return int.TryParse(user.FindFirstValue(CompanyIdClaim), out var id) ? id : null;
        }

        public static string GetDisplayName(this ClaimsPrincipal user)
        {
            var fullName = user.FindFirstValue(FullNameClaim);
            return string.IsNullOrWhiteSpace(fullName) ? user.Identity?.Name ?? "" : fullName;
        }

        public static string GetRoleLabel(this ClaimsPrincipal user)
        {
            foreach (var role in Roles.Names)
                if (user.IsInRole(role)) return Roles.DisplayName(role);
            return Roles.DisplayName(null);
        }
    }
}
