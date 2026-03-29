using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeXP_MIS.Services;

/// <summary>
/// Ensures the current request has a resolved tenant (BusinessId) for users who have one.
/// If the user is authenticated but the BusinessId claim is missing (e.g. old cookie or user
/// assigned to a business after login), we load it from the database and set it in HttpContext.Items
/// so TenantProvider can return it. This prevents "merged" data when the claim was never issued.
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            int? businessId = null;
            var claim = context.User.FindFirst(CoffeeXPClaimTypes.BusinessId);
            if (claim != null && int.TryParse(claim.Value, out var fromClaim))
            {
                businessId = fromClaim;
                _logger.LogDebug("Tenant from claim: BusinessId={BusinessId}", businessId);
            }

            if (!businessId.HasValue)
            {
                // SuperAdmin has no business; skip DB lookup on every request (role is in cookie claims).
                if (context.User.IsInRole("SuperAdmin"))
                {
                    _logger.LogDebug("Tenant resolution: SuperAdmin — skipping DB lookup.");
                }
                else
                {
                    var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    if (!string.IsNullOrEmpty(userId))
                    {
                        using (var scope = context.RequestServices.CreateScope())
                        {
                            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<CoffeeXP_MIS.Models.ApplicationUser>>();
                            var user = await userManager.FindByIdAsync(userId);
                            if (user == null)
                            {
                                _logger.LogWarning("Tenant resolution: user not found. UserId={UserId}", userId);
                            }
                            else if (user.BusinessId != null)
                            {
                                businessId = user.BusinessId.Value;
                                _logger.LogDebug("Tenant from DB: UserId={UserId}, BusinessId={BusinessId}", userId, businessId);
                            }
                            else
                            {
                                _logger.LogWarning(
                                    "Tenant resolution: user has no BusinessId. UserId={UserId}, Email={Email}. Assign business in Super Admin > Users/Businesses, then user must log out and back in.",
                                    userId, user.Email ?? "(null)");
                            }
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Tenant resolution: authenticated but no NameIdentifier claim. User might be missing claims.");
                    }
                }
            }

            if (businessId.HasValue)
            {
                context.Items[TenantProvider.HttpContextItemsKey] = businessId.Value;
                _logger.LogDebug("Tenant set in Items: BusinessId={BusinessId}", businessId.Value);
            }

            // Log when authenticated user has no tenant (skip for SuperAdmin — expected)
            if (!businessId.HasValue && !context.User.IsInRole("SuperAdmin"))
            {
                var email = context.User.FindFirst(ClaimTypes.Email)?.Value ?? context.User.Identity?.Name ?? "(unknown)";
                _logger.LogInformation(
                    "Authenticated user has no tenant. Email={Email}. They will be redirected from tenant-scoped pages or get errors on save.",
                    email);
            }
        }

        await _next(context);
    }
}
