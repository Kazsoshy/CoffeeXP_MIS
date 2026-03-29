using System.Security.Claims;

namespace CoffeeXP_MIS.Services;

/// <summary>
/// Reads current tenant (BusinessId) from the authenticated user's claims.
/// Claim must be added at sign-in (e.g. via UserClaimsPrincipalFactory).
/// </summary>
public sealed class TenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TenantProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>Key used by TenantResolutionMiddleware when BusinessId claim is missing (e.g. old cookie).</summary>
    public const string HttpContextItemsKey = "CurrentBusinessId";

    public int? CurrentBusinessId
    {
        get
        {
            var ctx = _httpContextAccessor.HttpContext;
            if (ctx?.User?.Identity?.IsAuthenticated != true)
                return null;
            var claim = ctx.User.FindFirst(CoffeeXPClaimTypes.BusinessId);
            if (claim != null && int.TryParse(claim.Value, out var fromClaim))
                return fromClaim;
            if (ctx.Items[HttpContextItemsKey] is int fromItems)
                return fromItems;
            return null;
        }
    }
}

/// <summary>Claim type for CoffeeXP multi-tenant context.</summary>
public static class CoffeeXPClaimTypes
{
    public const string BusinessId = "http://schemas.coffeexp.com/claims/business_id";
}
