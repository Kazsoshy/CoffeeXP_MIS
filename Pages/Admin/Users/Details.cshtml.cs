using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Users;

[Authorize(Roles = "SuperAdmin,Admin")]
public class DetailsModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public DetailsModel(UserManager<ApplicationUser> userManager, ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _userManager = userManager;
        _db = db;
        _tenantProvider = tenantProvider;
    }

    public ApplicationUser? UserEntity { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
    public string? BusinessName { get; set; }
    /// <summary>True when the current user is viewing their own profile (no Edit shown).</summary>
    public bool IsViewingSelf { get; set; }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();

        var query = _db.Users.Include(u => u.Business).AsQueryable();
        if (!User.IsInRole("SuperAdmin"))
            query = query.Where(u => u.BusinessId == _tenantProvider.CurrentBusinessId);
        UserEntity = await query.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (UserEntity == null) return NotFound();

        if (!User.IsInRole("SuperAdmin") && UserEntity.BusinessId != _tenantProvider.CurrentBusinessId)
            return Forbid();

        Roles = await _userManager.GetRolesAsync(UserEntity);
        BusinessName = UserEntity.Business?.BusinessName;
        var currentUserId = _userManager.GetUserId(User);
        IsViewingSelf = currentUserId == UserEntity.Id;
        return Page();
    }
}
