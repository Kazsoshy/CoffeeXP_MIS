using System.ComponentModel.DataAnnotations;
using CoffeeXP_MIS.Data;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CoffeeXP_MIS.Pages.ExpenseCategories;

[Authorize(Roles = "Accountant")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;
    private readonly UserManager<ApplicationUser> _userManager;

    public CreateModel(ApplicationDbContext db, ITenantProvider tenantProvider, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _tenantProvider = tenantProvider;
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public sealed class InputModel
    {
        [Required, MaxLength(100)]
        [Display(Name = "Category name")]
        public string Name { get; set; } = string.Empty;
    }

    public IActionResult OnGet()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_tenantProvider.CurrentBusinessId.HasValue)
            return RedirectToPage("/NoBusinessAssigned");

        if (!ModelState.IsValid)
            return Page();

        var bid = _tenantProvider.CurrentBusinessId.Value;
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid))
        {
            ModelState.AddModelError(string.Empty, "User not found. Please sign in again.");
            return Page();
        }

        var category = new ExpenseCategory
        {
            BusinessId = bid,
            Name = Input.Name.Trim()
        };

        _db.ExpenseCategories.Add(category);
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Category created.";
        return RedirectToPage("Index");
    }
}

