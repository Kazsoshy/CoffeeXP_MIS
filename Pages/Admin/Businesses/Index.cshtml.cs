using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Admin.Businesses;

[Authorize(Roles = "SuperAdmin")]
public class IndexModel : PageModel
{
    private const int DefaultPageSize = 10;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public IList<BusinessViewModel> Businesses { get; set; } = new List<BusinessViewModel>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = DefaultPageSize;
    public int TotalPages => PageSize > 0 ? (TotalCount + PageSize - 1) / PageSize : 0;
    public bool ShowArchived { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string SubscriptionFilter { get; set; } = "All";

    [BindProperty(SupportsGet = true)]
    public string DateCreatedFilter { get; set; } = "All";

    [BindProperty(SupportsGet = true)]
    public string SortBy { get; set; } = "Name";

    [BindProperty(SupportsGet = true)]
    public bool SortDesc { get; set; }

    public async Task<IActionResult> OnGetAsync(bool showArchived = false, int page = 1)
    {
        ShowArchived = showArchived;
        PageNumber = page < 1 ? 1 : page;
        PageSize = DefaultPageSize;

        var now = System.DateTime.UtcNow;
        var query = _db.Businesses.AsNoTracking()
            .Include(b => b.Subscriptions.OrderByDescending(s => s.StartedAt).Take(1))
            .ThenInclude(s => s.Plan)
            .AsQueryable();

        if (ShowArchived)
            query = query.Where(b => b.Status == "archived");
        else
            query = query.Where(b => b.Status != "archived");

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(b => b.BusinessName.Contains(term) || (b.Email != null && b.Email.Contains(term)));
        }

        if (DateCreatedFilter == "Last7")
        {
            var cutoff = now.AddDays(-7);
            query = query.Where(b => b.CreatedAt >= cutoff);
        }
        else if (DateCreatedFilter == "Last30")
        {
            var cutoff = now.AddDays(-30);
            query = query.Where(b => b.CreatedAt >= cutoff);
        }

        var adminRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
        var adminUserIds = adminRole != null
            ? await _db.UserRoles.Where(ur => ur.RoleId == adminRole.Id).Select(ur => ur.UserId).ToListAsync()
            : new List<string>();
        var tenantUsers = await _db.Users.Where(u => u.BusinessId != null).ToListAsync();
        var userRoles = new Dictionary<string, IList<string>>();
        foreach (var u in tenantUsers)
        {
            var roles = await _userManager.GetRolesAsync(u);
            userRoles[u.Id] = roles;
        }

        var list = await query.ToListAsync();

        // Persist expired trial: set SubscriptionStatus to Expired so DB matches middleware and display
        var expiredTrialIds = list
            .Where(b => b.SubscriptionStatus == "Trial" && (!b.TrialEndsAt.HasValue || b.TrialEndsAt <= now))
            .Select(b => b.BusinessId)
            .ToList();
        if (expiredTrialIds.Count > 0)
        {
            var toUpdate = await _db.Businesses.Where(b => expiredTrialIds.Contains(b.BusinessId)).ToListAsync();
            foreach (var b in toUpdate)
            {
                b.SubscriptionStatus = "Expired";
            }
            await _db.SaveChangesAsync();
        }

        var viewModels = list.Select(b =>
        {
            var sub = b.Subscriptions.FirstOrDefault();
            var status = ResolveDisplayStatus(b, sub, now);
            var planName = sub?.Plan?.Name;
            if (string.IsNullOrEmpty(planName))
                planName = status == "Expired" ? "Expired" : "—";
            return new BusinessViewModel
            {
                BusinessId = b.BusinessId,
                BusinessName = b.BusinessName,
                PlanName = planName,
                Status = status,
                SubscriptionStatus = b.SubscriptionStatus,
                TrialEndsAt = b.TrialEndsAt,
                CreatedAt = b.CreatedAt,
                AdminCount = tenantUsers.Count(u => u.BusinessId == b.BusinessId && userRoles.GetValueOrDefault(u.Id)?.Contains("Admin") == true),
                UserCount = tenantUsers.Count(u => u.BusinessId == b.BusinessId),
                IsArchived = b.Status == "archived"
            };
        }).ToList();

        if (SubscriptionFilter != "All")
        {
            viewModels = SubscriptionFilter switch
            {
                "Trial" => viewModels.Where(v => v.Status == "Trial").ToList(),
                "Active" => viewModels.Where(v => v.Status == "Active").ToList(),
                "Expired" => viewModels.Where(v => v.Status == "Expired").ToList(),
                "Suspended" => viewModels.Where(v => v.Status == "Suspended").ToList(),
                _ => viewModels
            };
        }

        viewModels = SortBy switch
        {
            "Created" => SortDesc ? viewModels.OrderByDescending(v => v.CreatedAt).ToList() : viewModels.OrderBy(v => v.CreatedAt).ToList(),
            "Admins" => SortDesc ? viewModels.OrderByDescending(v => v.AdminCount).ToList() : viewModels.OrderBy(v => v.AdminCount).ToList(),
            "Users" => SortDesc ? viewModels.OrderByDescending(v => v.UserCount).ToList() : viewModels.OrderBy(v => v.UserCount).ToList(),
            _ => SortDesc ? viewModels.OrderByDescending(v => v.BusinessName).ToList() : viewModels.OrderBy(v => v.BusinessName).ToList()
        };

        TotalCount = viewModels.Count;
        Businesses = viewModels
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return Page();
    }

    private static string ResolveDisplayStatus(Business b, Subscription? sub, System.DateTime now)
    {
        if (b.Status == "suspended" || b.Status == "Suspended") return "Suspended";
        if (b.Status == "archived") return "Archived";
        if (sub?.Status == "trial" && b.TrialEndsAt.HasValue && b.TrialEndsAt > now) return "Trial";
        if (sub?.Status == "active" && (sub.EndsAt == null || sub.EndsAt > now)) return "Active";
        if (sub != null && sub.EndsAt.HasValue && sub.EndsAt <= now) return "Expired";
        // Trial that has ended: show Expired (align with SubscriptionService which redirects to Billing)
        if (b.SubscriptionStatus == "Trial" && (!b.TrialEndsAt.HasValue || b.TrialEndsAt <= now)) return "Expired";
        if (b.SubscriptionStatus == "Trial") return "Trial";
        if (b.SubscriptionStatus == "Active") return "Active";
        return "Expired";
    }

    public async Task<IActionResult> OnPostSuspendAsync(int id)
    {
        var b = await _db.Businesses.FindAsync(id);
        if (b == null) return NotFound();
        b.Status = "suspended";
        b.SubscriptionStatus = "Suspended";
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"{b.BusinessName} has been suspended.";
        return RedirectToPage(new { Search, SubscriptionFilter, DateCreatedFilter, SortBy, SortDesc });
    }

    public async Task<IActionResult> OnPostReactivateAsync(int id)
    {
        var b = await _db.Businesses.FindAsync(id);
        if (b == null) return NotFound();
        b.Status = "active";
        b.SubscriptionStatus = "Active";
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"{b.BusinessName} has been reactivated.";
        return RedirectToPage(new { Search, SubscriptionFilter, DateCreatedFilter, SortBy, SortDesc });
    }

    public async Task<IActionResult> OnPostArchiveAsync(int id)
    {
        var b = await _db.Businesses.FindAsync(id);
        if (b == null) return NotFound();
        b.Status = "archived";
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"{b.BusinessName} has been archived.";
        return RedirectToPage(new { Search, SubscriptionFilter, DateCreatedFilter, SortBy, SortDesc });
    }

    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        var b = await _db.Businesses.FindAsync(id);
        if (b == null) return NotFound();
        b.Status = "active";
        if (string.IsNullOrEmpty(b.SubscriptionStatus) || b.SubscriptionStatus == "archived") b.SubscriptionStatus = "Active";
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"{b.BusinessName} has been restored.";
        return RedirectToPage(new { showArchived = true });
    }

    public class BusinessViewModel
    {
        public int BusinessId { get; set; }
        public string BusinessName { get; set; } = string.Empty;
        public string PlanName { get; set; } = "—";
        public string Status { get; set; } = string.Empty;
        public string SubscriptionStatus { get; set; } = string.Empty;
        public DateTime? TrialEndsAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public int AdminCount { get; set; }
        public int UserCount { get; set; }
        public bool IsArchived { get; set; }
    }
}
