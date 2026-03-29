using System.Security.Claims;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Hosting;

namespace CoffeeXP_MIS.Pages;

[Authorize]
public class NoBusinessAssignedModel : PageModel
{
    private readonly IWebHostEnvironment _env;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IServiceProvider _serviceProvider;

    public NoBusinessAssignedModel(
        IWebHostEnvironment env,
        IHttpContextAccessor httpContextAccessor,
        IServiceProvider serviceProvider)
    {
        _env = env;
        _httpContextAccessor = httpContextAccessor;
        _serviceProvider = serviceProvider;
    }

    public bool IsSuperAdmin => User.IsInRole("SuperAdmin");

    /// <summary>Only set in Development. Shows why the app thinks this user has no tenant.</summary>
    public TenantDiagnostic? Diagnostic { get; private set; }

    public void OnGet()
    {
        if (!_env.IsDevelopment()) return;

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst(ClaimTypes.Email)?.Value ?? User.Identity?.Name ?? "(unknown)";
        var claim = User.FindFirst(CoffeeXPClaimTypes.BusinessId)?.Value;
        var ctx = _httpContextAccessor.HttpContext;
        int? fromItems = null;
        if (ctx?.Items != null && ctx.Items.TryGetValue(TenantProvider.HttpContextItemsKey, out var itemVal) && itemVal is int itemsBusinessId)
            fromItems = itemsBusinessId;

        int? fromDb = null;
        string? dbError = null;
        if (!string.IsNullOrEmpty(userId))
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Models.ApplicationUser>>();
                var user = userManager.FindByIdAsync(userId).GetAwaiter().GetResult();
                if (user != null)
                    fromDb = user.BusinessId;
                else
                    dbError = "User not found by Id (check IsActive or wrong Id).";
            }
            catch (Exception ex)
            {
                dbError = ex.Message;
            }
        }
        else
        {
            dbError = "No NameIdentifier claim.";
        }

        Diagnostic = new TenantDiagnostic
        {
            CurrentUserEmail = email,
            UserId = userId ?? "(none)",
            BusinessIdFromClaim = claim,
            BusinessIdFromItems = fromItems,
            BusinessIdFromDb = fromDb,
            DbError = dbError
        };
    }

    public class TenantDiagnostic
    {
        public string CurrentUserEmail { get; init; } = "";
        public string? UserId { get; init; }
        public string? BusinessIdFromClaim { get; init; }
        public int? BusinessIdFromItems { get; init; }
        public int? BusinessIdFromDb { get; init; }
        public string? DbError { get; init; }
    }
}
