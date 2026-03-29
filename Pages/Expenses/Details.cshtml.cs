using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Expenses;

[Authorize(Roles = "Accountant")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public DetailsModel(ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _db = db;
        _tenantProvider = tenantProvider;
    }

    public Expense? Expense { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        Expense = await _db.Expenses
            .IgnoreQueryFilters()
            .Include(e => e.ExpenseCategory)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ExpenseId == id && e.BusinessId == bid);

        if (Expense == null) return NotFound();
        return Page();
    }
}

