using System.Security.Claims;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CoffeeXP_MIS.Services;

/// <summary>
/// Adds CoffeeXP tenant claim (BusinessId) to the user's principal at sign-in.
/// Enables TenantProvider to read current business without a DB call per request.
/// </summary>
public sealed class ApplicationUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public ApplicationUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : base(userManager, roleManager, optionsAccessor)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.BusinessId.HasValue)
            identity.AddClaim(new Claim(CoffeeXPClaimTypes.BusinessId, user.BusinessId.Value.ToString()));
        return identity;
    }
}
