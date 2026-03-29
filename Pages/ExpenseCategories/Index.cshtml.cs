using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.ExpenseCategories;

[Authorize(Roles = "Accountant")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public IndexModel(ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _db = db;
        _tenantProvider = tenantProvider;
    }

    public IList<ExpenseCategory> Categories { get; set; } = new List<ExpenseCategory>();

    [BindProperty(SupportsGet = true)]
    public bool ShowArchived { get; set; }

    public async Task OnGetAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
        {
            Categories = new List<ExpenseCategory>();
            return;
        }

        var bid = _tenantProvider.CurrentBusinessId.Value;

        if (ShowArchived)
        {
            Categories = await _db.ExpenseCategories
                .IgnoreQueryFilters()
                .Where(c => c.BusinessId == bid && c.DeletedAt != null)
                .OrderBy(c => c.Name)
                .AsNoTracking()
                .ToListAsync();
        }
        else
        {
            Categories = await _db.ExpenseCategories
                .OrderBy(c => c.Name)
                .AsNoTracking()
                .ToListAsync();
        }
    }

    /// <summary>Archive (soft delete) category. Safe when expenses are assigned — no FK error.</summary>
    public async Task<IActionResult> OnPostArchiveAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var cat = await _db.ExpenseCategories.FirstOrDefaultAsync(c => c.ExpenseCategoryId == id && c.BusinessId == bid);
        if (cat == null) return NotFound();

        cat.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Category archived. Existing expenses keep their category; it will no longer appear in dropdowns.";
        return RedirectToPage(new { ShowArchived = false });
    }

    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var cat = await _db.ExpenseCategories.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.ExpenseCategoryId == id && c.BusinessId == bid);
        if (cat == null) return NotFound();

        cat.DeletedAt = null;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Category restored.";
        return RedirectToPage(new { ShowArchived = true });
    }
}

