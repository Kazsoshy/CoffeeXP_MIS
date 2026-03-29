using System.Linq;
using Microsoft.AspNetCore.Http;

namespace CoffeeXP_MIS.Services;

/// <summary>
/// For Company Admin (and other tenant users): redirect to billing if subscription is expired.
/// Super Admin and tenant-scoped paths that don't require subscription (billing page, logout) are excluded.
/// </summary>
public sealed class SubscriptionCheckMiddleware
{
    private static readonly string[] AllowedPaths = { "/Billing", "/Account", "/Identity", "/Error", "/NoBusinessAssigned", "/api/paymongo" };

    private readonly RequestDelegate _next;

    public SubscriptionCheckMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantProvider tenantProvider, ISubscriptionService subscriptionService)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        if (context.User.IsInRole("SuperAdmin"))
        {
            await _next(context);
            return;
        }

        var bid = tenantProvider.CurrentBusinessId;
        if (!bid.HasValue)
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value ?? "";
        if (AllowedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        var isActive = await subscriptionService.IsSubscriptionActiveAsync(bid.Value);
        if (isActive)
        {
            await _next(context);
            return;
        }

        context.Response.Redirect("/Billing");
    }
}
