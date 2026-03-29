using System.Linq;
using Microsoft.AspNetCore.Http;

namespace CoffeeXP_MIS.Services;

/// <summary>
/// Redirects to /NoBusinessAssigned when the user is authenticated but has no current tenant (BusinessId)
/// and tries to access a tenant-scoped page (Products, Categories, Sales, etc.).
/// Must run after TenantResolutionMiddleware so Items["CurrentBusinessId"] is set when the user has a business.
/// </summary>
public sealed class RequireBusinessMiddleware
{
    private static readonly string[] TenantScopedPathPrefixes =
    {
        "/Products", "/Categories", "/Inventory", "/InventoryItems",
        "/Sales", "/SaleDetails", "/Expenses", "/Budgets", "/POS"
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<RequireBusinessMiddleware> _logger;

    public RequireBusinessMiddleware(RequestDelegate next, ILogger<RequireBusinessMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public Task InvokeAsync(HttpContext context)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return _next(context);
        }

        var path = context.Request.Path.Value ?? "";
        if (path.StartsWith("/NoBusinessAssigned", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Account", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Identity", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Error", StringComparison.OrdinalIgnoreCase))
        {
            return _next(context);
        }

        if (!TenantScopedPathPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            return _next(context);
        }

        var hasBusiness = context.Items.TryGetValue(TenantProvider.HttpContextItemsKey, out var value) &&
                          value is int;

        if (!hasBusiness)
        {
            var email = context.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? context.User?.Identity?.Name ?? "(unknown)";
            _logger.LogInformation(
                "Redirecting to NoBusinessAssigned: path={Path}, user={Email} (no CurrentBusinessId in Items).",
                path, email);
            context.Response.Redirect("/NoBusinessAssigned");
            return Task.CompletedTask;
        }

        return _next(context);
    }
}
