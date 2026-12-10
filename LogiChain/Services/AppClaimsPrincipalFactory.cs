using System.Security.Claims;
using LogiChain.Helpers;
using LogiChain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace LogiChain.Services
{
    // Adds the user's company and full name to the auth cookie so controllers can scope data without a DB hit
    public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
    {
        public AppClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);
            if (user.CompanyId.HasValue)
                identity.AddClaim(new Claim(ClaimsPrincipalExtensions.CompanyIdClaim, user.CompanyId.Value.ToString()));
            if (!string.IsNullOrWhiteSpace(user.FullName))
                identity.AddClaim(new Claim(ClaimsPrincipalExtensions.FullNameClaim, user.FullName));
            return identity;
        }
    }
}
