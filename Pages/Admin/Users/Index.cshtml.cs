using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;

namespace CoffeeXP_MIS.Pages.Admin.Users;

[Authorize(Roles = "SuperAdmin,Admin")]
public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IArchiveService _archiveService;
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public IndexModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IArchiveService archiveService, ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _archiveService = archiveService;
        _db = db;
        _tenantProvider = tenantProvider;
    }

    private const int DefaultPageSize = 10;

    public IList<UserWithRolesViewModel> Users { get; private set; } = new List<UserWithRolesViewModel>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;
    public int TotalPages => PageSize > 0 ? (TotalCount + PageSize - 1) / PageSize : 0;
    public bool ShowDeactivated { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    /// <summary>Super Admin only: filter by business ID. Null/0 = all businesses.</summary>
    [BindProperty(SupportsGet = true)]
    public int? BusinessFilter { get; set; }

    /// <summary>Super Admin only: list of businesses for the filter dropdown.</summary>
    public IList<BusinessFilterOption> BusinessFilterOptions { get; set; } = new List<BusinessFilterOption>();

    public class BusinessFilterOption
    {
        public int BusinessId { get; set; }
        public string BusinessName { get; set; } = string.Empty;
    }

    /// <summary>True when current user is Super Admin: show only Admin-role accounts and "Admin accounts" UI.</summary>
    public bool IsSuperAdminView => User.IsInRole("SuperAdmin");

    public class UserWithRolesViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string? Email { get; set; }
        /// <summary>FirstName LastName or Email if names missing.</summary>
        public string DisplayName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public IList<string> Roles { get; set; } = new List<string>();
        public bool IsActive { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string? BusinessName { get; set; }
        /// <summary>Display text for last login (e.g. "—", "2 hours ago").</summary>
        public string LastLoginDisplay { get; set; } = "—";
    }

    public async Task OnGetAsync(bool showDeactivated = false, int page = 1)
    {
        ShowDeactivated = showDeactivated;
        PageNumber = page < 1 ? 1 : page;
        PageSize = DefaultPageSize;
        var result = new List<UserWithRolesViewModel>();
        var currentBusinessId = _tenantProvider.CurrentBusinessId;

        // Super Admin: only monitor Admin-role accounts (one per business)
        if (User.IsInRole("SuperAdmin"))
        {
            BusinessFilterOptions = await _db.Businesses
                .Where(b => b.Status != "archived")
                .OrderBy(b => b.BusinessName)
                .Select(b => new BusinessFilterOption { BusinessId = b.BusinessId, BusinessName = b.BusinessName })
                .ToListAsync();

            var adminRole = await _roleManager.FindByNameAsync("Admin");
            if (adminRole != null)
            {
                var adminUserIds = await _db.UserRoles.Where(ur => ur.RoleId == adminRole.Id).Select(ur => ur.UserId).ToListAsync();
                if (showDeactivated)
                {
                    IQueryable<ApplicationUser> deactivatedQuery = _db.Users.IgnoreQueryFilters()
                        .Where(u => !u.IsActive && adminUserIds.Contains(u.Id))
                        .Include(u => u.Business);
                    if (BusinessFilter.HasValue && BusinessFilter.Value > 0)
                        deactivatedQuery = deactivatedQuery.Where(u => u.BusinessId == BusinessFilter.Value);
                    var deactivated = await deactivatedQuery.ToListAsync();
                    foreach (var user in deactivated)
                    {
                        var roles = await _userManager.GetRolesAsync(user);
                        if (!MatchesSearch(user)) continue;
                        result.Add(new UserWithRolesViewModel
                        {
                            Id = user.Id,
                            Email = user.Email,
                            DisplayName = user.DisplayName,
                            PhoneNumber = user.PhoneNumber,
                            Roles = roles,
                            IsActive = false,
                            DeletedAt = user.DeletedAt,
                            BusinessName = user.Business?.BusinessName,
                            LastLoginDisplay = "—"
                        });
                    }
                }
                else
                {
                    IQueryable<ApplicationUser> usersQuery = _db.Users
                        .Where(u => adminUserIds.Contains(u.Id))
                        .Include(u => u.Business);
                    if (BusinessFilter.HasValue && BusinessFilter.Value > 0)
                        usersQuery = usersQuery.Where(u => u.BusinessId == BusinessFilter.Value);
                    var users = await usersQuery.ToListAsync();
                    foreach (var user in users)
                    {
                        var roles = await _userManager.GetRolesAsync(user);
                        if (!MatchesSearch(user)) continue;
                        result.Add(new UserWithRolesViewModel
                        {
                            Id = user.Id,
                            Email = user.Email,
                            DisplayName = user.DisplayName,
                            PhoneNumber = user.PhoneNumber,
                            Roles = roles,
                            IsActive = user.IsActive,
                            DeletedAt = user.DeletedAt,
                            BusinessName = user.Business?.BusinessName,
                            LastLoginDisplay = "—"
                        });
                    }
                }
            }
        }
        // Admin: only users already in their business (team). No unassigned list — new users are auto-assigned when created.
        else
        {
            if (showDeactivated)
            {
                var deactivatedQuery = _db.Users.IgnoreQueryFilters().Where(u => !u.IsActive);
                if (currentBusinessId.HasValue)
                    deactivatedQuery = deactivatedQuery.Where(u => u.BusinessId == currentBusinessId.Value);
                var deactivated = await deactivatedQuery.ToListAsync();
                foreach (var user in deactivated)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    if (!MatchesSearch(user)) continue;
                    result.Add(new UserWithRolesViewModel { Id = user.Id, Email = user.Email, DisplayName = user.DisplayName, PhoneNumber = user.PhoneNumber, Roles = roles, IsActive = false, DeletedAt = user.DeletedAt, LastLoginDisplay = "—" });
                }
            }
            else
            {
                var usersQuery = _userManager.Users.AsQueryable();
                if (currentBusinessId.HasValue)
                    usersQuery = usersQuery.Where(u => u.BusinessId == currentBusinessId.Value);
                var users = await usersQuery.ToListAsync();
                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    if (!MatchesSearch(user)) continue;
                    result.Add(new UserWithRolesViewModel { Id = user.Id, Email = user.Email, DisplayName = user.DisplayName, PhoneNumber = user.PhoneNumber, Roles = roles, IsActive = user.IsActive, DeletedAt = user.DeletedAt, LastLoginDisplay = "—" });
                }
            }
        }

        TotalCount = result.Count;
        Users = result.Skip((PageNumber - 1) * PageSize).Take(PageSize).ToList();
    }

    private bool MatchesSearch(ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(Search)) return true;
        var term = Search.Trim();
        return (user.DisplayName?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
            || (user.Email?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
            || (user.FirstName?.Contains(term, StringComparison.OrdinalIgnoreCase) == true)
            || (user.LastName?.Contains(term, StringComparison.OrdinalIgnoreCase) == true);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var currentUserId = _userManager.GetUserId(User);
        if (id == currentUserId)
        {
            TempData["UserMessage"] = "You cannot deactivate your own account.";
            return RedirectToPage();
        }
        var targetUser = await _userManager.FindByIdAsync(id);
        if (targetUser == null) return NotFound();
        if (await _userManager.IsInRoleAsync(targetUser, "SuperAdmin"))
        {
            TempData["UserMessage"] = "SuperAdmin cannot be deactivated.";
            return RedirectToPage();
        }
        if (!User.IsInRole("SuperAdmin") && await _userManager.IsInRoleAsync(targetUser, "Admin"))
        {
            TempData["UserMessage"] = "Only SuperAdmin can deactivate Admin users.";
            return RedirectToPage();
        }
        await _archiveService.DeactivateUserAsync(id);
        TempData["UserMessage"] = $"User {targetUser.Email} has been deactivated.";
        return RedirectToPage("Index", new { Search, ShowDeactivated = ShowDeactivated, BusinessFilter = BusinessFilter, page = PageNumber });
    }

    public async Task<IActionResult> OnPostReactivateAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var targetUser = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (targetUser == null) return NotFound();
        if (!User.IsInRole("SuperAdmin"))
        {
            var currentBid = _tenantProvider.CurrentBusinessId;
            if (!currentBid.HasValue || targetUser.BusinessId != currentBid.Value)
            {
                TempData["UserMessage"] = "You can only reactivate users in your business.";
                return RedirectToPage();
            }
        }
        await _archiveService.ReactivateUserAsync(id);
        TempData["UserMessage"] = $"{targetUser.Email} has been reactivated.";
        return RedirectToPage("Index", new { Search, ShowDeactivated = true, BusinessFilter = BusinessFilter, page = PageNumber });
    }
}

