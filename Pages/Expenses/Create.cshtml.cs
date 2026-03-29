using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CoffeeXP_MIS.Pages.Expenses;

[Authorize(Roles = "Accountant")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITenantProvider _tenantProvider;
    private readonly ILogger<CreateModel> _logger;

    [ActivatorUtilitiesConstructor]
    public CreateModel(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ITenantProvider tenantProvider,
        ILogger<CreateModel> logger)
    {
        _context = context;
        _userManager = userManager;
        _tenantProvider = tenantProvider;
        _logger = logger;
    }

    [BindProperty]
    public Expense Expense { get; set; } = new();

    [BindProperty]
    public IFormFile? ReceiptFile { get; set; }

    public SelectList CategorySelectList { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");
        Expense.ExpenseDate = DateTime.UtcNow.Date;
        await LoadCategoriesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid))
        {
            ModelState.AddModelError(string.Empty, "User not found. Please sign in again.");
            return Page();
        }

        Expense.RecordedByUserId = uid;
        Expense.BusinessId = _tenantProvider.CurrentBusinessId.Value;

        if (ReceiptFile != null && ReceiptFile.Length > 0)
        {
            Expense.ReceiptUrl = await SaveReceiptAsync(Expense.BusinessId, ReceiptFile);
        }

        if (Expense.ExpenseCategoryId.HasValue)
        {
            var catName = await _context.ExpenseCategories.Where(c => c.ExpenseCategoryId == Expense.ExpenseCategoryId.Value).Select(c => c.Name).FirstOrDefaultAsync();
            Expense.Category = catName ?? Expense.Category;
        }

        // RecordedByUserId and BusinessId are set in code, not from the form — remove any validation errors for them
        ModelState.Remove($"{nameof(Expense)}.{nameof(Expense.RecordedByUserId)}");
        ModelState.Remove($"{nameof(Expense)}.{nameof(Expense.BusinessId)}");

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return Page();
        }

        try
        {
            _context.Expenses.Add(Expense);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Expense recorded.";
            return RedirectToPage("./Index");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("business", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Your account is not assigned to a business, or the business was not found. Contact Super Admin or try logging out and back in.");
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save expense for BusinessId={BusinessId}", Expense.BusinessId);
            ModelState.AddModelError(string.Empty, "Could not save the expense. Please check the details and try again. If the problem continues, contact support.");
            return Page();
        }
    }

    private async Task LoadCategoriesAsync()
    {
        var cats = await _context.ExpenseCategories.OrderBy(c => c.Name).AsNoTracking().ToListAsync();
        CategorySelectList = new SelectList(cats, "ExpenseCategoryId", "Name", Expense.ExpenseCategoryId);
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
