using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;

namespace CoffeeXP_MIS.Pages.Expenses;

[Authorize(Roles = "Accountant")]
public class IndexModel : PageModel
{
    private const int PageSize = 20;

    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;

    public IndexModel(ApplicationDbContext db, ITenantProvider tenantProvider)
    {
        _db = db;
        _tenantProvider = tenantProvider;
    }

    public IList<Expense> Expenses { get; set; } = new List<Expense>();

    public IList<ExpenseCategory> Categories { get; set; } = new List<ExpenseCategory>();

    public decimal TotalExpensesThisMonth { get; set; }
    public decimal TotalExpensesThisYear { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? DateTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public bool ShowDeleted { get; set; }

    public int TotalCount { get; set; }
    public int TotalPages { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        if (PageNumber < 1) PageNumber = 1;

        Categories = await _db.ExpenseCategories
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync();

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var yearStart = new DateTime(now.Year, 1, 1);

        // Summaries should exclude deleted expenses
        TotalExpensesThisMonth = await _db.Expenses
            .Where(e => e.ExpenseDate >= monthStart && e.ExpenseDate < monthStart.AddMonths(1))
            .SumAsync(e => e.Amount);

        TotalExpensesThisYear = await _db.Expenses
            .Where(e => e.ExpenseDate >= yearStart && e.ExpenseDate < yearStart.AddYears(1))
            .SumAsync(e => e.Amount);

        IQueryable<Expense> q = _db.Expenses
            .Include(e => e.ExpenseCategory)
            .AsNoTracking();

        // Deleted view: bypass query filter and only show deleted for this business
        if (ShowDeleted)
        {
            var bid = _tenantProvider.CurrentBusinessId.Value;
            q = _db.Expenses
                .IgnoreQueryFilters()
                .Where(e => e.BusinessId == bid && e.DeletedAt != null)
                .Include(e => e.ExpenseCategory)
                .AsNoTracking();
        }

        if (DateFrom.HasValue)
            q = q.Where(e => e.ExpenseDate >= DateFrom.Value.Date);
        if (DateTo.HasValue)
            q = q.Where(e => e.ExpenseDate < DateTo.Value.Date.AddDays(1));
        if (CategoryId.HasValue)
            q = q.Where(e => e.ExpenseCategoryId == CategoryId.Value);
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            q = q.Where(e =>
                e.ExpenseName.Contains(term) ||
                (e.Notes != null && e.Notes.Contains(term)));
        }

        TotalCount = await q.CountAsync();
        TotalPages = (int)Math.Ceiling(TotalCount / (double)PageSize);
        if (TotalPages == 0) TotalPages = 1;
        if (PageNumber > TotalPages) PageNumber = TotalPages;

        Expenses = await q
            .OrderByDescending(e => e.ExpenseDate)
            .ThenByDescending(e => e.ExpenseId)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostSoftDeleteAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var exp = await _db.Expenses.FirstOrDefaultAsync(e => e.ExpenseId == id && e.BusinessId == bid);
        if (exp == null) return NotFound();

        exp.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Expense deleted.";
        return RedirectToPage(new { PageNumber, DateFrom, DateTo, CategoryId, Search, ShowDeleted = false });
    }

    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var exp = await _db.Expenses.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.ExpenseId == id && e.BusinessId == bid);
        if (exp == null) return NotFound();

        exp.DeletedAt = null;
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Expense restored.";
        return RedirectToPage(new { PageNumber, DateFrom, DateTo, CategoryId, Search, ShowDeleted = true });
    }
}
