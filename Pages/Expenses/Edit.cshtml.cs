using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Expenses;

[Authorize(Roles = "Accountant")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;
    private readonly UserManager<ApplicationUser> _userManager;

    public EditModel(ApplicationDbContext db, ITenantProvider tenantProvider, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _tenantProvider = tenantProvider;
        _userManager = userManager;
    }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public Expense Expense { get; set; } = new();

    [BindProperty]
    public IFormFile? ReceiptFile { get; set; }

    public SelectList CategorySelectList { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var exp = await _db.Expenses.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.ExpenseId == id && e.BusinessId == bid);
        if (exp == null) return NotFound();

        if (exp.DeletedAt != null) return RedirectToPage("Index", new { showDeleted = true });

        Id = id;
        Expense = exp;

        await LoadCategoriesAsync();
        return Page();
    }

    private async Task LoadCategoriesAsync()
    {
        var cats = await _db.ExpenseCategories.OrderBy(c => c.Name).AsNoTracking().ToListAsync();
        CategorySelectList = new SelectList(cats, "ExpenseCategoryId", "Name", Expense.ExpenseCategoryId);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var existing = await _db.Expenses.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.ExpenseId == Id && e.BusinessId == bid);
        if (existing == null) return NotFound();
        if (existing.DeletedAt != null) return RedirectToPage("Index", new { showDeleted = true });

        // Only allow editing business-relevant fields
        existing.ExpenseName = Expense.ExpenseName;
        existing.Amount = Expense.Amount;
        existing.ExpenseDate = Expense.ExpenseDate;
        existing.ExpenseCategoryId = Expense.ExpenseCategoryId;
        existing.Notes = Expense.Notes;

        // Keep legacy text in sync for reporting/backward compatibility
        if (Expense.ExpenseCategoryId.HasValue)
        {
            var catName = await _db.ExpenseCategories.Where(c => c.ExpenseCategoryId == Expense.ExpenseCategoryId.Value).Select(c => c.Name).FirstOrDefaultAsync();
            existing.Category = catName ?? existing.Category;
        }

        if (ReceiptFile != null && ReceiptFile.Length > 0)
        {
            var url = await SaveReceiptAsync(bid, ReceiptFile);
            existing.ReceiptUrl = url;
        }

        // ModelState contains entries for Expense.* bound model; validate after mapping
        ModelState.Remove($"{nameof(Expense)}.{nameof(Expense.RecordedByUserId)}");
        ModelState.Remove($"{nameof(Expense)}.{nameof(Expense.BusinessId)}");

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return Page();
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Expense updated.";
        return RedirectToPage("Details", new { id = existing.ExpenseId });
    }

    private static async Task<string> SaveReceiptAsync(int businessId, IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp", ".pdf" };
        if (!allowed.Contains(ext))
            throw new InvalidOperationException("Unsupported receipt format. Use PNG, JPG, WEBP, or PDF.");

        var root = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "receipts", businessId.ToString());
        Directory.CreateDirectory(root);

        var safeName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(root, safeName);
        await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(fs);
        }

        return $"/uploads/receipts/{businessId}/{safeName}";
    }
}

